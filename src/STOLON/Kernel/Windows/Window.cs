using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using STOLON;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    [Flags]
    public enum Sides
    {
        None = 0,
        Left = 1,
        Top = 2,
        Right = 4,
        Bottom = 8,
        Any = Left | Top | Right | Bottom,
    }

    [Dependency(ServiceLifetime.Singleton)]
    public sealed class WindowDependencies
    {
        public required Kernel Kernel { get; init; }
        public required ITexture2DCollection Textures { get; init; }
        public required IFont2DCollection Fonts { get; init; }
        public required IInputManager Input { get; init; }
        public required FoliageEngine FoliageEngine { get; init; }
    }

    public enum WindowStatus
    {
        Open,
        Closed,
        PendingClosed,
    }

    public abstract class Window : IComponent
    {
        private readonly record struct WindowButtonDrawInfo(WindowButton Button, Rectangle Bounds);

        private readonly ITexture2DCollection _textures;
        private readonly Kernel _kernel;
        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;
        private readonly FoliageEngine _foliageEngine;

        public bool IsDraggable { get; protected set; }
        public bool IsResizable { get; protected set; }
        public bool IsBorderless { get; protected set; }

        public bool IsFocus => this == _kernel.FocussedWindow;

        /// <summary>
        /// Gets if there can only be one instance of this <see cref="Window"/>. Should be constant and the same for each <see cref="Window"/> of the same type.
        /// </summary>
        public bool IsSingleInstance { get; protected set; }

        public WindowStatus Status { get; private set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // hmm
        private Point AdjustSizeForBorder(Point size)
        {
            if (IsBorderless) return size;

            return new Point(size.X + Border.AddedWidth, size.Y + Border.AddedHeight);
        }

        public Point? MaxSize
        {
            get
            {
                Point? s = ((ResizeController)Controllers["resize"]).MaxSize;
                return s is null ? null : AdjustSizeForBorder(s.Value);
            }
            set
            {
                ((ResizeController)Controllers["resize"]).MaxSize = value is null ? null : AdjustSizeForBorder(value.Value);
            }
        }

        public Point? MinSize
        {
            get
            {
                Point? s = ((ResizeController)Controllers["resize"]).MinSize;
                return s is null ? null : AdjustSizeForBorder(s.Value);
            }
            set
            {
                Point? s = value;
                ((ResizeController)Controllers["resize"]).MinSize = value is null ? null : AdjustSizeForBorder(value.Value);
            }
        }

        public string Name { get; set; }

        public ControllerCollection Controllers { get; }

        /// <summary>
        /// Gets the <see cref="WindowShellRegion"/> bound to this <see cref="Window"/> instance or <see langword="null"/> if this window is not bound to any region.
        /// </summary>
        public WindowShellRegion? BoundRegion
        {
            get;
            internal set;
        }

        /// <summary>
        /// Gets if this <see cref="Window"/> is currently locked to the <see cref="BoundRegion"/>. 
        /// Locked windows are always drawn by the <see cref="BoundRegion"/> instead of the <see cref="Kernel"/>. 
        /// When this is <see langword="true"/>, <see cref="IsDrawnByKernel"/> is always <see langword="false"/>.
        /// </summary>
        public bool IsLocked => BoundRegion is not null && BoundRegion.IsLockActive();

        private bool _isDrawnByKernel;

        /// <summary>
        /// Gets or sets whenever  <see cref="Update(int)"/> and <see cref="Draw(DrawingContext)"/> get called by the <see cref="Kernel"/>.
        /// </summary>
        public bool IsDrawnByKernel
        {
            get => _isDrawnByKernel;
            set
            {
                if (IsLocked) throw new InvalidOperationException("Cannot change IsDrawnByKernel for locked window.");

                _isDrawnByKernel = value;
            }
        }
        public Rectangle InnerBounds
        {
            get => _innerBounds;
            set
            {
                if (_innerBounds == value) return;

                _innerBounds = value;
                UpdateBounds();
            }
        }

        public Rectangle OuterBounds
        {
            get
            {
                return new Rectangle(
                    InnerBounds.Location + new Point(-Border.PaddingLeft, -Border.PaddingBottom),
                    InnerBounds.Size + new Point(Border.AddedWidth, Border.AddedHeight)
                );
            }
            set
            {
                InnerBounds =
                    new Rectangle(
                        value.Location + new Point(Border.PaddingLeft, Border.PaddingBottom),
                        value.Size + new Point(-Border.AddedWidth, -Border.AddedHeight)
                    );
            }
        }

        public Rectangle TitlebarBounds
        {
            get
            {
                int titlebarHeight = WindowButton.Size + ButtonSpacing * 2;
                return new Rectangle(
                    OuterBounds.X,
                    OuterBounds.Y + OuterBounds.Height - titlebarHeight,
                    OuterBounds.Width,
                    titlebarHeight
                );
            }
        }

        public Vector2 Position // could be optimised by offsetting rectangles instead.
        {
            get => OuterBounds.Location.ToVector2();
            set
            {
                if (OuterBounds.Location == value.ToPoint()) return;

                OuterBounds = new Rectangle(value.ToPoint(), OuterBounds.Size);
            }
        }

        public bool IsResizing => ((ResizeController)Controllers["resize"]).IsResizing;

        public Matrix Transform { get; private set; }
        public Matrix DrawTransform { get; private set; }
        public Border Border { get; }
        public Window? ParentWindow => _parentWindow;
        public ReadOnlyCollection<Window> ChildWindows { get; }
        protected IReadOnlyDictionary<Type, WindowButton> Buttons => _buttons;

        private Rectangle _innerBounds;
        private Rectangle _resizeBounds; // slightly inflated outerbounds.
        private TypeDictionary<WindowButton> _buttons;
        private WindowButtonDrawInfo[] _orderedButtons;
        private Font2D _nameFont;
        private bool _isInitialized;
        private Foliage _topFoliage;
        private Rectangle _maybeButtonsBounds;
        private List<Window> _childWindows;
        private Window? _parentWindow;

        private const int ButtonSpacing = 2;
        private const int ResizeBorderAllowance = 6;

        protected Window(WindowDependencies deps, int innerSizeX, int innerSizeY)
        {
            _textures = deps.Textures;
            _kernel = deps.Kernel;
            _fonts = deps.Fonts;
            _input = deps.Input;
            _foliageEngine = deps.FoliageEngine;
            _nameFont = _fonts.Medium;

            _buttons = new TypeDictionary<WindowButton>();
            _orderedButtons = Array.Empty<WindowButtonDrawInfo>();
            _childWindows = new List<Window>();
            _parentWindow = null;

            ChildWindows = _childWindows.AsReadOnly();

            IsDrawnByKernel = true;
            IsSingleInstance = false;
            Border = new Border(_textures["UI\\Window\\window-border"], 15, 1, 1, 1);
            Name = string.Empty;
            Status = WindowStatus.Open;

            Point freeWindowPos = deps.Kernel.GetFreeWindowPos(innerSizeX, innerSizeY);
            InnerBounds = new Rectangle(freeWindowPos.X, freeWindowPos.Y, innerSizeX, innerSizeY);

            Controllers = new ControllerCollection();
            Controllers.Add("drag", new DragController(_input,
                () => ShouldInitiateDrag(),
                () => Position,
                v =>
                {
                    if (!IsLocked) // this is important because even when a drag is initiated, if IsLocked changes, 
                    {
                        Position = v;
                    }
                }));
            Controllers.Add("resize", new ResizeController(_input,
                () =>
                {
                    if (IsLocked) return GetMouseSides() & (Sides.Right | Sides.Bottom); // only right and bottom sides are resizable when locked.
                    return GetMouseSides();
                },
                () => OuterBounds,
                v => OuterBounds = v,
                () => Focus()));
            Controllers.Add("wiggle", new WiggleController());
            Controllers.Add("flash", new FlashController());

            IsDraggable = true;
            IsResizable = true; // temp.

            MinSize = new Point(80, 20);
            //MaxSize = new Point(200);

            _topFoliage = Foliage.FromRectangle(_foliageEngine, OuterBounds, maxReachFunction: f =>
            {
                float result = 500;

                result *= 1f - MathF.Sin(MathF.PI * f);
                result += 20;

                return (int)result;
            }, drawCorners: true);

            _kernel.RegisterWindow(this);

            _isInitialized = true;
        }

        internal void SetStatus(WindowStatus status)
        {
            Status = status;
        }

        public void TriggerWiggle() => ((WiggleController)Controllers["wiggle"]).Trigger();

        public void TriggerFlash() => ((FlashController)Controllers["flash"]).Trigger();

        public void Resize(Sides sides, int newSize)
        {
            if ((sides & Sides.Right) != 0)
            {
                OuterBounds = new Rectangle(OuterBounds.X, OuterBounds.Y, newSize, OuterBounds.Height);
            }

            if ((sides & Sides.Top) != 0)
            {
                OuterBounds = new Rectangle(OuterBounds.X, OuterBounds.Y, OuterBounds.Width, newSize);
            }

            if ((sides & Sides.Left) != 0)
            {
                int delta = newSize - OuterBounds.Width;
                OuterBounds = new Rectangle(OuterBounds.X - delta, OuterBounds.Y, newSize, OuterBounds.Height);
            }

            if ((sides & Sides.Bottom) != 0)
            {
                int delta = newSize - OuterBounds.Height;
                OuterBounds = new Rectangle(OuterBounds.X, OuterBounds.Y - delta, OuterBounds.Width, newSize);
            }
        }

        public void Close()
        {
            Status = WindowStatus.PendingClosed;

            foreach (Window childWindow in _childWindows)
            {
                childWindow.Close();
            }
        }

        public void BindChildWindow(Window child)
        {
            _childWindows.Add(child);
            child.RegisterParent(this);
        }

        public void UnbindChildWindow(Window child)
        {
            _childWindows.Remove(child);
            child.UnregisterParent(this);
        }

        private void UnregisterParent(Window window)
        {
            _parentWindow = null;
        }

        internal void RegisterParent(Window parent)
        {
            if (_parentWindow is not null)
            {
                throw new InvalidOperationException($"Window already has parent.");
            }

            _parentWindow = parent;
        }

        #region DRAG_CHECKS

        private bool ShouldInitiateDrag()
        {
            return IsDraggable &&
                _input.Mouse.IsClicked(MouseButton.Left) &&
                !_input.Mouse.IsDoubleClicked(MouseButton.Left) &&
                !IsLocked &&
                IsMouseOnTitlebar() &&
                GetMouseSides() == Sides.None;
        }

        private Sides GetMouseSides()
        {
            if (!(_input.Mouse.IsOn(this) || _input.Mouse.IsOn<Shell>()) || MaybeHoveringButton()) return Sides.None;
            if (!IsResizable) return Sides.None;

            Vector2 mousePos = _input.Mouse.Position;
            Rectangle bounds = OuterBounds;

            bool onLeft = Math.Abs(mousePos.X - bounds.Left) < ResizeBorderAllowance && mousePos.Y >= bounds.Top && mousePos.Y <= bounds.Bottom;
            bool onRight = Math.Abs(mousePos.X - bounds.Right) < ResizeBorderAllowance && mousePos.Y >= bounds.Top && mousePos.Y <= bounds.Bottom;
            bool onTop = Math.Abs(mousePos.Y - bounds.Bottom) < ResizeBorderAllowance && mousePos.X >= bounds.Left && mousePos.X <= bounds.Right; // inverted Y
            bool onBottom = Math.Abs(mousePos.Y - bounds.Top) < ResizeBorderAllowance && mousePos.X >= bounds.Left && mousePos.X <= bounds.Right; // inverted Y

            Sides hitSides = 0;

            if (onLeft) hitSides |= Sides.Left;
            if (onRight) hitSides |= Sides.Right;
            if (onTop) hitSides |= Sides.Top;
            if (onBottom) hitSides |= Sides.Bottom;

            return hitSides;
        }

        private bool CanMouseInitDrag()
        {
            return _input.Mouse.IsClicked(MouseButton.Left) &&
                !IsLocked &&
                !MaybeHoveringButton();
        }

        #endregion

        private void UpdateBounds()
        {
            _resizeBounds = OuterBounds;

            _resizeBounds.Inflate(ResizeBorderAllowance, ResizeBorderAllowance);

            UpdateButtons();

            if (_isInitialized)
            {
                _topFoliage.SetPoints(new Vector2(OuterBounds.Left, OuterBounds.Bottom), new Vector2(OuterBounds.Right, OuterBounds.Bottom));

                OnBoundsChanged();
            }
        }

        protected virtual void OnBoundsChanged() { }

        private void UpdateButtons()
        {
            if (Buttons.Count == 0)
            {
                _orderedButtons = Array.Empty<WindowButtonDrawInfo>();
                _maybeButtonsBounds = Rectangle.Empty;
            }
            _orderedButtons = Buttons.Values.OrderBy(b => b.Order).Select((b, i) =>
                new WindowButtonDrawInfo(b,
                    new Rectangle((OuterBounds.Location.ToVector2() + new Vector2(OuterBounds.Width - ButtonSpacing - WindowButton.Size - (WindowButton.Size + ButtonSpacing) * i, OuterBounds.Height - WindowButton.Size - ButtonSpacing)).ToPoint(), new Point(WindowButton.Size))
                )
            ).ToArray();

            _maybeButtonsBounds = GetMaybeButtonBounds();
        }

        private bool IsMouseOnTitlebar()
        {
            return TitlebarBounds.Contains(_input.Mouse.Position) && !MaybeHoveringButton();
        }

        protected void AddButton<TButton>(TButton button) where TButton : WindowButton
        {
            if (button.HasWindow) throw new InvalidOperationException($"Cannot add button to multiple windows. Button is already added to '{button.Window}'.");

            _buttons.Add(button);

            button.BindTo(this);

            UpdateButtons();
        }

        protected void RemoveButton<TButton>() where TButton : WindowButton
        {
            WindowButton button = _buttons.GetValue<TButton>();

            _buttons.Remove<TButton>();

            button.Unbind();

            UpdateButtons();
        }

        protected Vector2 ScreenToLocal(Point screenPosition) => ScreenToLocal(screenPosition.ToVector2());
        protected Vector2 ScreenToLocal(Vector2 screenPosition)
        {
            return screenPosition - InnerBounds.Location.ToVector2();
        }

        protected Vector2 LocalToScreen(Point screenPosition) => LocalToScreen(screenPosition.ToVector2());
        protected Vector2 LocalToScreen(Vector2 screenPosition)
        {
            return screenPosition + InnerBounds.Location.ToVector2();
        }

        private Rectangle GetMaybeButtonBounds()
        {
            int mbbWidth = _orderedButtons.Length * (WindowButton.Size + ButtonSpacing) + ButtonSpacing;
            int mbbHeight = (WindowButton.Size + ButtonSpacing) + ButtonSpacing;

            return new Rectangle(OuterBounds.X + OuterBounds.Width - mbbWidth, OuterBounds.Y + OuterBounds.Height - mbbHeight, mbbWidth, mbbHeight);
        }

        private bool MaybeHoveringButton()
        {
            return _maybeButtonsBounds.Contains(_input.Mouse.Position);
        }

        public bool TryLock()
        {
            if (BoundRegion is null) return false;
            if (!BoundRegion.TryLockWindow()) return false;
            TriggerFlash();
            return true;
        }

        public void Lock()
        {
            if (!TryLock())
                throw new InvalidOperationException("Cannot lock window: window is not bound to a region, or is already locked.");
        }

        public bool TryUnlock()
        {
            if (BoundRegion is null) return false;
            if (!BoundRegion.TryUnlockWindow()) return false;
            Position += new Vector2(10);
            TriggerFlash();
            return true;
        }

        public void Unlock()
        {
            if (!TryUnlock())
                throw new InvalidOperationException("Cannot unlock window: window is not bound to a region, or is not locked.");
        }

        /// <summary>
        /// Brings this window to the front of the <see cref="Kernel"/> drawing order.
        /// Only calls <see cref="OnFocused()"/> if this window isn't focussed already.
        /// </summary>
        public void Focus()
        {
            if (_kernel.Focus(this)) // only run OnFocus if focussing changed anything
            {
                OnFocused();
            }
        }

        protected virtual void OnFocused() { }

        public Vector2 GetButtonPos(int index)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Buttons.Count);
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            return OuterBounds.Location.ToVector2() + new Vector2(OuterBounds.Width - 2 - WindowButton.Size - (WindowButton.Size + 2) * index, OuterBounds.Height - WindowButton.Size - 2);
        }

        public void Update(int elapsedMilliseconds)
        {
            bool foundButton = false; // it should not be possible to click two buttons at once anyways
            bool isMouseOnThis = _input.Mouse.IsOn(this);

            Position += new Vector2(((WiggleController)Controllers["wiggle"]).OnPixelDelta, 0f);

            Controllers.Update(elapsedMilliseconds);

            for (int i = 0; i < _orderedButtons.Length; i++)
            {
                ref WindowButtonDrawInfo buttonInfo = ref _orderedButtons[i];

                if (!foundButton && isMouseOnThis && buttonInfo.Bounds.Contains(_input.Mouse.Position))
                {
                    foundButton = true;

                    buttonInfo.Button.Hover(this);

                    if (_input.Mouse.IsClicked(MouseButton.Left))
                        buttonInfo.Button.Click(this);
                }
                else
                {
                    buttonInfo.Button.Default(this);
                }
            }

            if (((DragController)Controllers["drag"]).IsDragging && BoundRegion is not null)
            {
                if (BoundRegion.Bounds.Contains(_input.Mouse.Position))
                    TryLock();
                else
                    TryUnlock();
            }

            if (BoundRegion is not null &&
                _input.Mouse.IsDoubleClicked(MouseButton.Left) &&
                IsMouseOnTitlebar())
            {
                if (IsLocked)
                    TryUnlock();
                else
                    TryLock();
            }

            DrawTransform = Matrix.CreateTranslation(InnerBounds.Location.X, InnerBounds.Location.Y, 0);
            Transform = Matrix.Invert(DrawTransform);

            UpdateContents(elapsedMilliseconds);
        }

        protected virtual void UpdateContents(int elapsedMilliseconds) { }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.DrawArea(InnerBounds, Color.Black);

            DrawingContext.DrawingParameters drawContextDrawingParameters = drawingContext.GetDrawingParameters();

            drawingContext.SetDrawingParameters(scissorArea: InnerBounds, transformMatrix: DrawTransform);

            drawingContext.RegisterDraw(this, IsResizable ? _resizeBounds : OuterBounds);

            DrawContents(drawingContext);

            drawingContext.SetDrawingParameters(drawContextDrawingParameters);

            drawingContext.DrawBorderAround(Border, InnerBounds);

            for (int i = 0; i < _orderedButtons.Length; i++)
            {
                drawingContext.Draw(_orderedButtons[i].Button.Texture, GetButtonPos(i));
            }

            drawingContext.DrawString(_nameFont, Name, OuterBounds.Location.ToVector2() + new Vector2(3, (int)(OuterBounds.Height - 15 + _nameFont.Dimensions.Y / 2 - 3)));

            FlashController flash = (FlashController)Controllers["flash"];
            if (flash.IsVisible)
            {
                drawingContext.DrawDither(OuterBounds.Location.ToVector2(), OuterBounds.Size, flash.Progress, Color.White);
            }

            //if (_input.IsMouseFocus(this))
            //{
            //    drawingContext.DrawArea(OuterBounds, Color.Green);
            //}

            if (!IsLocked)
            {
                _topFoliage.Draw(drawingContext);
            }
        }

        internal void PostDraw(DrawingContext drawingContext) // purelly so foliage draws over everything in the shell
        {
            Debug.Assert(IsLocked);

            _topFoliage.Draw(drawingContext);
        }

        protected abstract void DrawContents(DrawingContext drawingContext);
    }
}