using Microsoft.Xna.Framework;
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
    public class PlayerWindow : Window
    {
        private readonly Board _board;
        private readonly IInputManager _input;
        private readonly IFont2DCollection _fonts;
        public Entity Entity { get; }

        private readonly ITexture2DCollection _textures;

        public const int Size = 128;
        public const int StatsWidth = 96;
        public const int BarWidth = 8;
        public const int CornerBlocksOrderContainerColumnCount = 2;

        private StatsView _statsView;
        private float _statsShowCoefficient;

        private float _barCoefficient;
        private Vector2 _barPos;

        private Texture2DAtlas _fanAtlas;
        private AnimationController _fanAnimationController;
        private const int FanSize = 13;

        public PlayerWindow(WindowDependencies deps, Board board, Entity entity) : base(deps, Size, Size)
        {
            _board = board;
            _input = deps.Input;
            Entity = entity;
            _textures = deps.Textures;
            _fonts = deps.Fonts;

            //_cornerBlocksOrderContainer = new CornerBlocksOrderContainer(deps.Input, [
            //    new TextureElement("activate_ability1", deps.Textures["UI\\Window\\window_button_unlock"]),
            //    new TextureElement("activate_ability2", deps.Textures["UI\\Window\\window_button_unlock"]),
            //    new TextureElement("activate_ability3", deps.Textures["UI\\Window\\window_button_unlock"]),
            //], new Vector2(Size - CornerBlocksOrderContainer.ButtonSize * CornerBlocksOrderContainerColumnCount + CornerBlocksOrderContainerColumnCount, 0), CornerBlocksOrderContainerColumnCount);

            //_cornerBlocksOrderContainer = new CornerBlocksOrderContainer(deps.Input, [
            //    new TextElement("go_tab_1", "1", deps.Fonts.Medium),
            //    new TextElement("go_tab_2", "2", deps.Fonts.Medium),
            //    new TextElement("go_tab_3", "3", deps.Fonts.Medium),
            //], new Vector2(Size - CornerBlocksOrderContainer.ButtonSize * CornerBlocksOrderContainerColumnCount + CornerBlocksOrderContainerColumnCount, 0), CornerBlocksOrderContainerColumnCount);

            _statsView = new StatsView(deps.Fonts.Medium);
            _fanAtlas = Texture2DAtlas.Create("fan_atlas", _textures["UI\\fan-13"], FanSize, FanSize);
            _fanAnimationController = new AnimationController(_fanAtlas.RegionCount);

            IsResizable = false;

            Name = entity.Definition.Name + $"(Player {board.State.GetPlayerIndex(entity) + 1})";

            //AddButton(new CloseWindowButton(deps.Textures));
        }

        private string GetName()
        {
            int playerIndex = _board.State.GetPlayerIndex(Entity);
            string windowName = Entity.Definition.Name + $" (Player {playerIndex + 1};{Board.GetPlayerSymbol(playerIndex)})";

            if (_board.State.CurrentEntity == Entity) windowName += " (Current)";

            return windowName;
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            Name = GetName();

            bool isMouseHovering = InnerBounds.Contains(_input.Mouse.Position) && _input.Mouse.IsOn(this);

            NumberHelper.Approach(ref _statsShowCoefficient, isMouseHovering ? 1 : 0, elapsedMilliseconds);

            List<Stat> stats = [
                //new Stat("SRAM", $"{Entity.TurnBytesRemaining}/{Entity.TurnBytesMax}kB({(Entity.TurnBytesRemaining/(float)Entity.TurnBytesMax) * 100f}%)"),
                new Stat("MEM", $"{(Entity.MEMBytesUsed / 1000f).ToString("0.0#")}/{(Entity.MEMBytesCapacity / 1000f).ToString("0.0#")}kB"),
                new Stat("MEM(%)", (Entity.MEMBytesUsed/(float)Entity.MEMBytesCapacity).ToString("P0")),
                Stat.CreateDivider(),
                //Stat.CreateReady("Ability", true),
            ];

            stats.AddRange(Entity.GetStats(_board.State));

            _statsView.SetStats(stats.ToArray());
            _statsView.Size = new Point(StatsWidth, Size);
            _statsView.Position = new Vector2(-StatsWidth + _statsShowCoefficient * (StatsWidth - BarWidth) + BarWidth, 0);
            _statsView.Update(elapsedMilliseconds);

            // bar
            _barPos = _statsView.Position + new Vector2(StatsWidth - BarWidth, 0);
            NumberHelper.Approach(ref _barCoefficient, (float)Entity.MEMBytesUsed / (float)Entity.MEMBytesCapacity, elapsedMilliseconds);

            // fan
            _fanAnimationController.Update(elapsedMilliseconds);
            _fanAnimationController.Speed = Math.Max(0.4f, MathF.Pow(Entity.MEMBytesUsed / (float)Entity.MEMBytesCapacity, 2));
        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            drawingContext.Draw(Entity.Definition.Mipmaps[128], Vector2.Zero);

            // statsview
            drawingContext.DrawArea(new Rectangle(_statsView.Position.ToPoint(), new Point(StatsWidth, Size)), Color.Black);
            drawingContext.DrawVerticalLine(_statsView.Position + new Vector2(StatsWidth, 0), Size, Color.White);
            _statsView.Draw(drawingContext);

            // statsview: bytes bar
            drawingContext.DrawVerticalLine(_barPos, Size, Color.White);
            drawingContext.DrawArea(new Rectangle(_barPos.ToPoint(), new Point(BarWidth, (int)(Size * _barCoefficient))), Color.White);

            drawingContext.DrawVerticalLine(_barPos + new Vector2(1, 0), Size, Color.Black);
            drawingContext.DrawVerticalLine(_barPos + new Vector2(BarWidth - 1, 0), Size, Color.Black);

            //drawingContext.DrawString(_fonts.Medium, "100kB", _barPos, rotation: 90);

            //drawingContext.DrawHorizontalLine(_statsView.Position + new Vector2(StatsWidth, 16), StatsWidth - _statsView.Position.X, Color.White);
            //drawingContext.DrawArea(new Rectangle(Point.Zero, new Point(Size, 12)), Color.Black);
            //drawingContext.DrawHorizontalLine(new Vector2(0, 12), Size, Color.White);

            drawingContext.Draw(_fanAtlas[_fanAnimationController.CurrentFrameIndex], _barPos + new Vector2(-FanSize - 1, Size - FanSize));
        }
    }
}
