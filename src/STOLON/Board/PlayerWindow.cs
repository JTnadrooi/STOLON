using MonoGame.Extended.ECS;
using NAudio.Codecs;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace STOLON
{
    public class EntityStatistic
    {
        public string Name { get; }
        public string Content { get; set; }

        public EntityStatistic(string name, string content)
        {
            Name = name;
            Content = content;
        }

        public override string ToString()
        {
            return $"{{Name: {Name}, Content: {Content}}}";
        }
    }

    public class PlayerWindow : Window
    {
        public class EntityStatsView : IComponent
        {
            public EntityStatistic[] Entries => _entries;

            private EntityStatistic[] _entries;
            private readonly Font2D _font;

            private Vector2 _textPos;
            private string _text;

            public EntityStatsView(Font2D font)
            {
                _font = font;
                _text = string.Empty;

                _entries = Array.Empty<EntityStatistic>();
            }

            public void SetEntries(ReadOnlySpan<EntityStatistic> entries)
            {
                _entries = entries.ToArray();
            }

            public void Update(int elapsedMilliseconds)
            {
                _text = Entries.Select(e => e.Name + ": " + e.Content).ToJoinedString("\n");
                Vector2 textSize = _font.FastMeasureMultiline(_text);

                _textPos = new Vector2(2, PlayerWindow.Size - textSize.Y - 3);
            }

            public void Draw(DrawingContext drawingContext)
            {
                if (Entries.Length > 0)
                {
                    drawingContext.DrawString(_font, _text, _textPos);
                }
            }
        }

        private enum WindowTab
        {
            Profile,
            Stats,
        }

        private readonly Board _board;
        private readonly IInputManager _input;
        private readonly IFont2DCollection _fonts;
        private readonly Entity _entity;

        private readonly ITexture2DCollection _textures;

        private const int Size = 128;
        private const int CornerBlocksOrderContainerColumnCount = 2;

        private WindowTab _currentTab;
        private EntityStatsView _statsView;
        private int _lastStatsUpdateMoveIndex;

        private ButterflyButton _butterflyButton;

        public PlayerWindow(WindowDependencies deps, Board board, Entity entity) : base(deps, Size, Size)
        {
            _board = board;
            _input = deps.Input;
            _entity = entity;
            _textures = deps.Textures;
            _fonts = deps.Fonts;

            _butterflyButton = new ButterflyButton(deps.Textures, deps.Fonts, deps.Input);

            //_cornerBlocksOrderContainer = new CornerBlocksOrderContainer(deps.Input, [
            //    new TextureElement("activate_ability1", deps.Textures["UI\\Window\\window_button_unlock"]),
            //    new TextureElement("activate_ability2", deps.Textures["UI\\Window\\window_button_unlock"]),
            //    new TextureElement("activate_ability3", deps.Textures["UI\\Window\\window_button_unlock"]),
            //], new Vector2(Size - CornerBlocksOrderContainer.ButtonSize * CornerBlocksOrderContainerColumnCount + CornerBlocksOrderContainerColumnCount, 0), CornerBlocksOrderContainerColumnCount);

            _lastStatsUpdateMoveIndex = -1; // ensure stat update on first frame

            //_cornerBlocksOrderContainer = new CornerBlocksOrderContainer(deps.Input, [
            //    new TextElement("go_tab_1", "1", deps.Fonts.Medium),
            //    new TextElement("go_tab_2", "2", deps.Fonts.Medium),
            //    new TextElement("go_tab_3", "3", deps.Fonts.Medium),
            //], new Vector2(Size - CornerBlocksOrderContainer.ButtonSize * CornerBlocksOrderContainerColumnCount + CornerBlocksOrderContainerColumnCount, 0), CornerBlocksOrderContainerColumnCount);

            _statsView = new EntityStatsView(deps.Fonts.Medium);

            IsResizable = false;

            Name = entity.Definition.Name + $"(Player {board.State.GetPlayerIndex(entity) + 1})";

            AddButton(new CloseWindowButton(deps.Textures));
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _butterflyButton.Position = new Vector2(InnerBounds.Width - _butterflyButton.Width, 0);
            _butterflyButton.Transform = Transform;
            _butterflyButton.Update(elapsedMilliseconds);

            _statsView.Update(elapsedMilliseconds);

            int playerIndex = _board.State.GetPlayerIndex(_entity);

            Name = _entity.Definition.Name + $" (Player {playerIndex + 1};{Board.GetPlayerSymbol(playerIndex)})";
            if (_board.State.CurrentEntity == _entity)
            {
                Name += " (Current)";
            }

            if (_board.State.CurrentMoveIndex != _lastStatsUpdateMoveIndex) // need to update stats
            {
                //Console.WriteLine("Updating stats (for entity)");
                _statsView.SetEntries(_entity.GetStats(_board.State));

                _lastStatsUpdateMoveIndex = _board.State.CurrentMoveIndex;
            }

            if (_butterflyButton.IsLeftClicked || _butterflyButton.IsRightClicked)
            {
                _currentTab = _currentTab == WindowTab.Profile ? WindowTab.Stats : WindowTab.Profile;
            }
            _butterflyButton.Text = _currentTab switch
            {
                WindowTab.Profile => "E", // entity
                WindowTab.Stats => "S",
                _ => string.Empty
            };
        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            switch (_currentTab)
            {
                case WindowTab.Profile:
                    drawingContext.Draw(_entity.Definition.Mipmaps[128], Vector2.Zero);
                    break;
                case WindowTab.Stats:
                    _statsView.Draw(drawingContext);
                    break;
                default:
                    break;
            }

            _butterflyButton.Draw(drawingContext);
        }
    }
}
