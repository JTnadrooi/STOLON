using MonoGame.Extended.Screens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class IntroScene : Scene
    {
        private readonly DialogueManager _dialogueManager;
        private readonly EntityDefinition[] _entityDefinitions;
        private readonly SceneManager _sceneManager;
        private Texture2D _pc;
        private Texture2D _pcCrack;

        private Vector2 _entityProfilePos = new Vector2(392, 266);

        private readonly FlashController _flash = new FlashController();
        private readonly ShakeController _shake = new ShakeController();

        private const float BlackDuration = 1000f; // full black, nothing shown
        private const float RevealDuration = 1000f; // pc only (after the flash)
        private const float EntityDuration = 80f; // each entity on screen
        private const float AfterEntitiesDuration = 1000f; // pc only, no entities
        private const float FadeDuration = 1000f; // fade to black

        private float EntitiesStart => BlackDuration + RevealDuration;
        private float EntitiesEnd => EntitiesStart + _entityDefinitions.Length * EntityDuration;
        private float AfterEntitiesEnd => EntitiesEnd + AfterEntitiesDuration;
        private float CrackTime => AfterEntitiesEnd;
        private float FadeStart => CrackTime + _shake.DurationMs;
        private float FadeEnd => FadeStart + FadeDuration;

        private float _elapsedMs;
        private int _currentEntityIndex = -1;
        private bool _flashTriggered;
        private bool _crackShown;
        private bool _fadeStarted;
        private bool _finished;

        public IntroScene(DialogueManager dialogueManager, ITexture2DCollection textures, EntityDefinition[] entityDefinitions, SceneManager sceneManager) : base("intro")
        {
            _dialogueManager = dialogueManager;
            _entityDefinitions = entityDefinitions;
            _sceneManager = sceneManager;
            _dialogueManager.Textframe.Hide = true;

            _pc = textures["pc"];
            _pcCrack = textures["pc-crack"];
        }

        protected override void UpdateInterface(int elapsedMilliseconds)
        {
            if (_sceneManager.SkipTarget == "shell")
            {
                _sceneManager.ChangeScene<ShellScene>();
            }

            _elapsedMs += elapsedMilliseconds;
            _flash.Update(elapsedMilliseconds);
            _shake.Update(elapsedMilliseconds);

            // end of the initial black screen, fire the flash and reveal the pc
            if (!_flashTriggered && _elapsedMs >= BlackDuration)
            {
                _flashTriggered = true;
                _flash.Trigger();
            }

            // entities appear
            if (_elapsedMs >= EntitiesStart && _elapsedMs < EntitiesEnd) _currentEntityIndex = (int)((_elapsedMs - EntitiesStart) / EntityDuration);
            else _currentEntityIndex = -1;

            // after a quiet, crack the screen and shake
            if (!_crackShown && _elapsedMs >= CrackTime)
            {
                _crackShown = true;
                _shake.Trigger();
            }

            // begin the fade to black
            if (!_fadeStarted && _elapsedMs >= FadeStart)
                _fadeStarted = true;

            // done
            if (!_finished && _elapsedMs >= FadeEnd)
            {
                _finished = true;

                _sceneManager.ChangeScene<ShellScene>();
            }
        }

        public override void Draw(DrawingContext drawingContext)
        {
            // full black
            if (_elapsedMs < BlackDuration)
                return;

            Rectangle screen = STOLON.Bounds;
            Vector2 shake = _shake.Offset;

            // the pc is visible from the moment the flash fires
            drawingContext.Draw(_pc, Vector2.Zero + shake);

            // Only one entity at a time and none once the entity phase ends
            if (_currentEntityIndex >= 0 && _currentEntityIndex < _entityDefinitions.Length)
                drawingContext.DrawEntity(_entityDefinitions[_currentEntityIndex], 128, _entityProfilePos + shake);

            // crack appears after the entities
            if (_crackShown)
                drawingContext.Draw(_pcCrack, Vector2.Zero + shake);

            // flash
            drawingContext.DrawFlash(_flash, screen);

            // fade to black
            if (_fadeStarted)
            {
                float progress = Math.Clamp((_elapsedMs - FadeStart) / FadeDuration, 0f, 1f);
                drawingContext.DrawDither(screen, progress, Color.Black);
            }
        }
    }
}