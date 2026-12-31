namespace STOLON
{
    public class BoardWindow : Window
    {
        public class ShortcutView : IComponent
        {
            public Rectangle _bounds;
            public const int BoundsMargin = 16;
            public const int MaxWidth = 96;

            private const int ButtonHeight = 16;
            private const int ElementMargin = 8;

            private const int VersusButtonSize = 16;
            private const string VersusText = "VS";

            private readonly BoardWindow _window;
            private StatsView _stats;
            private readonly TextButton _endTurnButton;
            private readonly TextButton _checkWinButton;
            private readonly TextButton _versusLeftButton;
            private readonly TextButton _versusRightButton;
            private TextButton? _currentPlayerButton;

            private Vector2 _versusTextPos;

            public ShortcutView(BoardWindow window)
            {
                _window = window;
                _stats = new StatsView(window._fonts.Medium);

                _checkWinButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "Check win",
                    HoverText = "> Check win <",
                    OnClick = () =>
                    {
                        if (_window.Board.State.CurrentEntity.MoveProvider is UserMoveProvider)
                        {
                            _window._board.MouseMode = BoardMouseMode.WinCheckInProgress;
                            _checkWinButton.Text = "[In progress]";
                            _checkWinButton.HoverText = "[In progress]";
                            _endTurnButton.IsLocked = true;
                            _window._selectAction = origin =>
                            {
                                if (!_window._shell.TryCommand("chwin " + Board.GetCoordsFromPoint(origin), out _, out _))
                                {
                                    //_shortcuts. _checkWinButton.TriggerWiggle();
                                }
                                _window._board.MouseMode = BoardMouseMode.Default;
                                _checkWinButton.Text = "Check win";
                                _checkWinButton.HoverText = "> Check win <";
                                _endTurnButton.IsLocked = false;
                            };
                        }
                        else
                        {
                            _checkWinButton.TriggerWiggle();
                        }
                    }
                };

                _endTurnButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "End turn",
                    HoverText = "> End turn <",
                    OnClick = () =>
                    {
                        if (!window._shell.TryCommand("tend" + (window._input.Keyboard.IsPressed(Keys.LeftShift) ? " --force" : string.Empty), out _, out _))
                        {
                            TriggerEndTurnWiggle();
                        }
                    }
                };

                _versusLeftButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player1.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player1);
                        playerWindow.Focus();
                        playerWindow.TriggerFlash();
                    }
                };
                _versusRightButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player2.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player2);
                        playerWindow.Focus();
                        playerWindow.TriggerFlash();
                    }
                };
            }

            public void TriggerEndTurnWiggle()
            {
                _endTurnButton.TriggerWiggle();
            }

            public void Update(int elapsedMilliseconds)
            {
                Rectangle boardBounds = _window._board.GetScreenBoardBounds();
                _bounds = new Rectangle(Math.Min(boardBounds.X - BoundsMargin - MaxWidth, -2), BoundsMargin, MaxWidth, _window.InnerBounds.Height - BoundsMargin * 2);

                // LAYOUT (from below): end turn button -> check win button -> vs row -> bars -> stats
                int endTurnY = _bounds.Y + ElementMargin;
                int checkWinY = endTurnY + ButtonHeight + ElementMargin;
                int versusY = checkWinY + ButtonHeight + ElementMargin;
                int barsY = versusY + VersusButtonSize + ElementMargin;
                int statsY = _bounds.Y + _bounds.Height - ElementMargin - _stats.Height;

                int barsHeight = _bounds.Height - (barsY - _bounds.Y) - _stats.Height - ElementMargin * 2;
                int bigButtonWidth = MaxWidth - ElementMargin * 2;

                // end turn
                _endTurnButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - bigButtonWidth) / 2),
                    endTurnY,
                    bigButtonWidth,
                    ButtonHeight);
                _endTurnButton.Transform = _window.Transform;
                _endTurnButton.Update(elapsedMilliseconds);

                // vs
                _versusLeftButton.Bounds = new Rectangle(_bounds.X + ElementMargin, versusY, VersusButtonSize, VersusButtonSize);
                _versusLeftButton.Transform = _window.Transform;
                _versusLeftButton.Update(elapsedMilliseconds);

                _versusRightButton.Bounds = new Rectangle(
                    _bounds.X + _bounds.Width - VersusButtonSize - ElementMargin,
                    versusY,
                    VersusButtonSize,
                    VersusButtonSize);
                _versusRightButton.Transform = _window.Transform;
                _versusRightButton.Update(elapsedMilliseconds);

                Vector2 versusTextSize = _window._fonts.Medium.FastMeasure(VersusText);
                _versusTextPos = Centering.Center(versusTextSize.ToPoint(), new Rectangle(_bounds.X, versusY, _bounds.Width, VersusButtonSize));
                NumberHelper.OnPixel(ref _versusTextPos);

                // check win
                _checkWinButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - bigButtonWidth) / 2),
                    checkWinY,
                    bigButtonWidth,
                    ButtonHeight);
                _checkWinButton.Transform = _window.Transform;
                _checkWinButton.Update(elapsedMilliseconds);

                // stats
                _stats.SetStats(_window._board.GetStats());
                _stats.Position = new Vector2(_bounds.X + ElementMargin - 2, statsY);
                _stats.Size = new Point(_bounds.Width - 2, _bounds.Height - (statsY - _bounds.Y) - 2);
                _stats.Update(elapsedMilliseconds);

                // misc
                _currentPlayerButton =
                    _window._board.State.CurrentEntity == _window._board.State.Player1 ? _versusLeftButton :
                    _window._board.State.CurrentEntity == _window._board.State.Player2 ? _versusRightButton :
                    null;
            }

            public void Draw(DrawingContext drawingContext)
            {
                drawingContext.DrawFilledRoundedRectangle(_bounds, insideColor: Color.Black);
                _stats.Draw(drawingContext);

                _endTurnButton.Draw(drawingContext);

                _versusLeftButton.Draw(drawingContext);
                drawingContext.DrawString(_window._fonts.Medium, VersusText, _versusTextPos, color: Color.White);
                _versusRightButton.Draw(drawingContext);

                _checkWinButton.Draw(drawingContext);

                Rectangle screenDrawBounds = _bounds;
                screenDrawBounds.X += _window.InnerBounds.X;
                screenDrawBounds.Y += _window.InnerBounds.Y;

                if (_currentPlayerButton != null)
                {
                    Rectangle highlightBounds = _currentPlayerButton.Bounds;
                    highlightBounds.Inflate(3, 3);
                    drawingContext.DrawRoundedRectangle(highlightBounds);
                }

                _checkWinButton.Draw(drawingContext);

                drawingContext.RegisterDraw(this, screenDrawBounds, _window);
            }
        }

        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;

        private readonly Address _address;
        private readonly Shell _shell;
        private readonly CommandManager _commandManager;

        public const int InitialSizeX = 352;
        public const int InitialSizeY = 256;

        private ShortcutView _shortcuts;

        private readonly Board _board;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;
        private readonly DialogueManager _dialogueManager;

        //private readonly Textframe _textframe;

        public Board Board => _board;
        public ShortcutView Shortcuts => _shortcuts;

        public float _targetZoom;
        public Vector2 _targetCameraPos;
        private Action<Point>? _selectAction;

        private MoveData[] _moveBuffer;
        private bool _pendingEnd;
        private Point[]? _winningFlashTiles;
        private int _winnerIndex;
        private bool _endAnimationStarted;
        private bool _endCanStartEndAnimation;
        private bool _comWinFound; // to prevent the ai from changing turns when win

        public BoardWindow(
            WindowDependencies deps,
            Shell shell,
            CommandManager commandManager,
            MoveHandlerRegistry moveHandlerRegistry,
            DialogueManager dialogueManager,
            Address address, Entity player1, Entity player2) : base(deps, InitialSizeX, InitialSizeY)
        {
            _fonts = deps.Fonts;
            _input = deps.Input;
            _commandManager = commandManager;
            _moveHandlerRegistry = moveHandlerRegistry;
            _dialogueManager = dialogueManager;
            //_textframe = textframe;
            _address = address;

            BoardState initialState = address.GetInitialState(player1, player2);

            _board = new Board(deps.Textures, deps.Fonts, initialState);
            _board.Camera.ScreenOffset = new Vector2(ComputeTargetCameraOffset(), 0); // 50
            _shortcuts = new ShortcutView(this);
            _shell = shell;
            _targetZoom = MathF.Max(0.45f, 4f / initialState.Dimensions.X) * 0.6f;
            _targetCameraPos = new Vector2(initialState.Dimensions.X / 2f, initialState.Dimensions.Y / 2f) * Board.TileSize;

            Board.Camera.Position = _targetCameraPos;

            IsSingleInstance = true;
            MinSize = new Point((int)(InitialSizeX * 1), (int)(InitialSizeY * .8));
            Name = "Board";

            _moveBuffer = new MoveData[_board.State.GetMaxMoves()];

            //((BoardCommandProvider)_commandManager.Engine.Providers["board"]))
            _commandManager.SetFlag(new BoardCommandFlag(this, player1));

            AddButton(new CloseWindowButton(deps.Textures));
            AddButton(new ToggleLockWindowButton(deps.Textures));

            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player1));
            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player2));
        }

        private float ComputeTargetCameraOffset()
        {
            if (InnerBounds.Width > 600)
                return 0;

            float boardLeftNoOffset = _board.Camera.ScreenSize.X / 2 - _board.Camera.Position.X * _targetZoom;

            float minBoardLeft = ShortcutView.MaxWidth + ShortcutView.BoundsMargin;

            return Math.Max(0, minBoardLeft - boardLeftNoOffset);
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _board.Transform = Transform;
            _board.Camera.Dimensions = InnerBounds.Size;

            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);

            if (IsFocus && !_shell.IsTyping)
            {
                if (_input.Keyboard.IsPressed(Keys.LeftShift))
                {
                    if (_input.Keyboard.IsPressed(Keys.D))
                        _targetCameraPos.X += 1;
                    if (_input.Keyboard.IsPressed(Keys.A))
                        _targetCameraPos.X += -1;

                    if (_input.Keyboard.IsPressed(Keys.W))
                        _targetCameraPos.Y += 1;
                    if (_input.Keyboard.IsPressed(Keys.S))
                        _targetCameraPos.Y += -1;
                }

                if (_input.Keyboard.IsClicked(Keys.Space))
                {
                    _shell.Command("tend" + (_input.Keyboard.IsPressed(Keys.LeftShift) ? " --force" : string.Empty));
                }
            }

            _targetZoom = 0.3f * Math.Min((float)_board.Camera.Dimensions.X / BoardWindow.InitialSizeX, (float)_board.Camera.Dimensions.Y / BoardWindow.InitialSizeY);

            float smoothness = 0.002f;
            bool followMouse = _input.Mouse.IsOn(Board);

            _board.Camera.Zoom += (_targetZoom - _board.Camera.Zoom) * 0.1f + (followMouse ? 1 : 0) * smoothness;
            _board.Camera.Position += (_targetCameraPos - _board.Camera.Position) * 0.1f + (worldMousePos - _board.Camera.Position) * smoothness * 2.5f * (followMouse ? 1 : 0);

            Entity currentEntity = Board.State.CurrentEntity;

            if (currentEntity.MoveProvider is UserMoveProvider userProvider)
            {
                if (_selectAction is null && userProvider.TryGetMoveCommand(Board.State, out string? command))
                {
                    Entity otherEntity = _board.State.OtherEntity;
                    _shell.Command(command);

                    if (otherEntity.MoveProvider is not UserMoveProvider)
                    {
                        Logging.Log($">starting wait for move by entity controlled by {otherEntity.MoveProvider}.");
                    }
                }
            }
            else if (!_comWinFound)
            {
                int moveCount = currentEntity.GetAvailableMoves(Board.State, _moveBuffer);
                if (currentEntity.MoveProvider.TryGetMove(Board.State, _moveBuffer.AsSpan(0, moveCount), out MoveProviderGetMoveResult? result))
                {
                    Logging.Log($"<entity controlled by {currentEntity.MoveProvider} picked move: {result.PickedMove}");

                    Point? possibleWinOrigin = Board.State.Apply(_moveHandlerRegistry, result.PickedMove, currentEntity);
                    DialoguePool? dialoguePool = result.EvaluatedMoveDatas is null
                        ? null
                        : currentEntity.Definition.GetDialoguePoolOnEvaluate(new GetDialoguePoolOnEvaluateContext(currentEntity, result.EvaluatedMoveDatas, result.PickedMove));
                    Array.Clear(_moveBuffer);

                    if (dialoguePool is not null)
                    {
                        Console.WriteLine("speaking");
                        _dialogueManager.Speak(dialoguePool);
                    }
                    if (currentEntity == _board.State.CurrentEntity)
                    {
                        Logging.Log($">starting wait for futher moves by entity controlled by {currentEntity.MoveProvider}.");
                    }

                    if (currentEntity.HasWon(_board.State, possibleWinOrigin))
                    {
                        EndGame(_board.State.GetPlayerIndex(currentEntity), possibleWinOrigin);
                        _comWinFound = true;
                    }
                }
            }

            if (_input.Mouse.IsOn<Board>())
            {
                Vector2 world = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);
                _board.HoveredTile = _board.GetTileAtWorldPosition(world);

                if (_input.Mouse.IsClicked(MouseButton.Left) && _selectAction is not null && _board.HoveredTile.HasValue)
                {
                    _selectAction.Invoke(_board.HoveredTile.Value);
                    _selectAction = null;
                }
            }
            else
            {
                _board.HoveredTile = null;
            }

            _shortcuts.Update(elapsedMilliseconds);
            float targetOffsetX = ComputeTargetCameraOffset();
            float lerpFactor = 1 - MathF.Pow(0.05f, elapsedMilliseconds / 1000.0f);
            float currentOffsetX = _board.Camera.ScreenOffset.X;
            float newOffsetX = currentOffsetX + (targetOffsetX - currentOffsetX) * lerpFactor;
            _board.Camera.ScreenOffset = new Vector2(newOffsetX, 0);

            _board.Update(elapsedMilliseconds);

            if (_pendingEnd)
            {
                if (_endAnimationStarted)
                {
                    if (!_board.AnimationIsInProgress)
                    {
                        _shell.WriteLine($"Ended game with {_board.State.GetPlayer(_winnerIndex)} (Player {_winnerIndex + 1})  as winner.");
                        Close();
                    }
                }
                else
                {
                    if (!_dialogueManager.Textframe.IsShowingDialogue)
                        _endCanStartEndAnimation = true;

                    if (_endCanStartEndAnimation && !_board.AnimationIsInProgress)
                    {
                        Console.WriteLine("starting end animation");
                        _board.StartEndAnimation(_winningFlashTiles!);
                        _endAnimationStarted = true;
                    }
                }
            }

            // temp

            //if (_input.Keyboard.IsClicked(Keys.OemCloseBrackets))
            //{
            //    // when doing this flash will not happen as origin will be null as target will not be found after move that leaves origin but turnend/ability move instead
            //    TileAttributes playerAttr = TileAttributes.Player1Occupied;

            //    _board.State.AddAttributes(new Point(0, 0), playerAttr | TileAttributes.Solid);
            //    _board.State.AddAttributes(new Point(1, 0), playerAttr | TileAttributes.Solid);
            //    _board.State.AddAttributes(new Point(2, 0), playerAttr | TileAttributes.Solid);
            //    _board.State.AddAttributes(new Point(3, 0), playerAttr | TileAttributes.Solid);
            //}
        }

        protected override void OnClose()
        {
            _commandManager.ClearFlag([typeof(BoardCommandFlag)]);
        }

        public PlayerWindow GetPlayerWindow(Entity player)
        {
            return ((PlayerWindow)ChildWindows.First(w => w is PlayerWindow playerWindow && playerWindow.Entity == player));
        }

        public Entity? GetComputerControlledEntity()
        {
            if (_board.State.Player1.MoveProvider is not UserMoveProvider) return _board.State.Player1;
            else if (_board.State.Player2.MoveProvider is not UserMoveProvider) return _board.State.Player2;
            else return null;
        }

        public void EndGame(int winnerIndex, Point? origin = null)
        {
            Entity winner = _board.State.GetPlayer(winnerIndex);

            Logging.Log(">requisting boardgame end sequence.");
            Logging.Log($"winner: {winner}, winnerIndex: {winnerIndex}");

            // do board animation
            _pendingEnd = true;
            if (origin is null) // todo: add animation when winning using a non-grav move
            {
                _winningFlashTiles = Array.Empty<Point>();
                Logging.Log("request end sequence planned with no flash tiles.");
            }
            else
            {
                _winningFlashTiles = _board.State.GetMatchingTiles(winner.GetSearchTargets(_board.State), origin.Value, winnerIndex);
                Logging.Log("request end sequence planned with flash tiles matching searchtarget.");
            }

            _winnerIndex = winnerIndex;

            // do winning dialogue (only if opponent isn't controlled by user)
            Entity? _comEntity = GetComputerControlledEntity();
            if (_comEntity is not null && _comEntity == winner)
            {
                Logging.Log(">winner controlled by computer, requesting ending dialogue from winner.");
                DialoguePool? dialoguePool = winner.Definition.GetDialoguePoolOnTerminalState(new GetDialoguePoolOnTerminalStateContext(winner, _board.State, winner));
                if (dialoguePool is not null)
                {
                    Logging.Log("<found, speaking.");
                    _dialogueManager.Speak(dialoguePool);
                }
            }
            else
            {
                Logging.Log("winner not controlled by computer, no dialogue will be requested.");
            }

        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            _board.Draw(drawingContext);

            drawingContext.RegisterDraw(_board, InnerBounds, this);

            _shortcuts.Draw(drawingContext);
        }
    }
}
