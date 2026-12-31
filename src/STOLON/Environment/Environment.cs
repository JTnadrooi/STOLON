namespace STOLON
{
    /// <summary>
    /// The enviroment of the <see cref="STOLON"/> game.
    /// </summary>
    [Dependency(ServiceLifetime.Singleton)]
    public class Environment : IComponent
    {
        private readonly IAudioEngine _audioEngine;
        private readonly ISceneManager _sceneManager;
        private readonly IOverlayManager _overlayManager;
        private readonly IEnumerable<EntityDefinition> _entities;
        private readonly Kernel _kernel;
        private readonly DialogueManager _dialogueManager;

        public Environment(
            IAudioEngine audioEngine,
            ISceneManager sceneManager,
            IOverlayManager overlayManager,
            Kernel kernel,
            DialogueManager dialogueManager,
            IEnumerable<EntityDefinition> entities)
        {
            _audioEngine = audioEngine;
            _sceneManager = sceneManager;
            _overlayManager = overlayManager;
            _entities = entities;
            _kernel = kernel;
            _dialogueManager = dialogueManager;
            _sceneManager = sceneManager;
        }

        public void Initialize()
        {
            Logging.Log(">[s]initialising environment");
            _sceneManager.ChangeScene<IntroScene>();
            //_sceneManager.ChangeScene<ShellScene>();

            //StolonGame.Instance.AudioEngine.SetPlayList(new Playlist(
            //    "debug1",
            //    "debug2"
            //));
            Logging.Success();
        }

        public void Update(int elapsedMilliseconds)
        {
            _dialogueManager.Update(elapsedMilliseconds);
            _sceneManager.Update(elapsedMilliseconds);
            _kernel.Update(elapsedMilliseconds);
            _audioEngine.Update(elapsedMilliseconds);
            _overlayManager.Update(elapsedMilliseconds);
        }

        public void Draw(DrawingContext drawingContext)
        {
            _sceneManager.Draw(drawingContext);
            _kernel.Draw(drawingContext);
            _dialogueManager.Draw(drawingContext);

            _overlayManager.Draw(drawingContext);
        }
    }
}
