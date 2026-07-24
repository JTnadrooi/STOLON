using MonoGame.Extended.ECS;
using NAudio.Codecs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class PlayerWindow : Window
    {
        internal bool IsCurrentPlayer;
        private readonly Board _board;
        private readonly IInputManager _input;
        private readonly Entity _entity;

        private readonly ITexture2DCollection _textures;
        private readonly CornerBlocksOrderContainer _cornerBlocksOrderContainer;

        private const int Size = 128;
        private const int CornerBlocksOrderContainerColumnCount = 2;

        public PlayerWindow(WindowDependencies deps, Board board, Entity entity) : base(deps, Size, Size)
        {
            _board = board;
            _input = deps.Input;
            _entity = entity;
            _textures = deps.Textures;

            _cornerBlocksOrderContainer = new CornerBlocksOrderContainer(deps.Input, [
                new TextureElement("activate_ability1", deps.Textures["UI\\Window\\window_button_unlock"]),
                new TextureElement("activate_ability2", deps.Textures["UI\\Window\\window_button_unlock"]),
                new TextureElement("activate_ability3", deps.Textures["UI\\Window\\window_button_unlock"]),
            ], new Vector2(Size - CornerBlocksOrderContainer.ButtonSize * CornerBlocksOrderContainerColumnCount + CornerBlocksOrderContainerColumnCount, 0), CornerBlocksOrderContainerColumnCount);

            IsResizable = false;

            Name = entity.Definition.Name + $"(Player {board.State.GetEntityIndex(entity) + 1})";

            AddButton(new CloseWindowButton(deps.Textures));
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _cornerBlocksOrderContainer.Transform = Transform;
            _cornerBlocksOrderContainer.Update(elapsedMilliseconds);
            //Console.WriteLine(_input.MouseOn);

            Name = _entity.Definition.Name + $"(Player {_board.State.GetEntityIndex(_entity) + 1})";
            if (_board.State.CurrentEntity == _entity)
            {
                Name += " (Current)";
            }
        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            drawingContext.Draw(_entity.Definition.Mipmaps[128], Vector2.Zero);

            _cornerBlocksOrderContainer.Draw(drawingContext);
        }
    }
}
