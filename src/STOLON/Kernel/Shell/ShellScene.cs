namespace STOLON
{
    public class ShellScene : Scene
    {
        private readonly ITexture2DCollection _textures;
        private readonly IRichLogger _logger;
        private readonly Shell _shell;
        private readonly ITextframe _textframe;
        private readonly IInputManager _input;

        private const int DivLength = 96;

        public ShellScene(IRichLogger logger, ITexture2DCollection textures, Shell shell, ITextframe textframe, IInputManager input) : base("shell")
        {
            _logger = logger;
            _textures = textures;
            _shell = shell;
            _textframe = textframe;
            _input = input;

            //_textframe.Hide = true;
            _textures = textures;
            _shell.Initialize();
            _shell.HasInputLine = true;

            _shell.WriteRegion(new LogoShellRegion(_shell, _textures));
            _shell.WriteLine(new string('=', DivLength));
            _shell.WriteLine(STOLON.GetSplashText());
            _shell.WriteLine(new string('=', DivLength));

            //RandRand(1000, 1000, Random.Shared);
            //throw new Exception();

            _shell.Command("sadr a16 silo silo --gm pvp");
            _shell.Command("stadr");

            //_shell.WriteWindow(new BoardWindow(STOLON.Services.Resolve<WindowDependencies>(),
            //    STOLON.Services.Resolve<IRichLogger>(),
            //    STOLON.Services.Resolve<Shell>(),
            //    STOLON.Services.Resolve<CommandManager>(),
            //    STOLON.Services.Resolve<MoveHandlerRegistry>(),
            //    new A16Address(),
            //    new SiloEntity(
            //        STOLON.Services.Resolve<SiloEntityDefinition>(),
            //        STOLON.Services.Resolve<Texture2DCollection>(),
            //        STOLON.Services.Resolve<MoveHandlerRegistry>(),
            //        new UserMoveProvider(STOLON.Services.Resolve<IInputManager>(), STOLON.Services.Resolve<Kernel>(), STOLON.Services.Resolve<MoveHandlerRegistry>())
            //    ),
            //    STOLON.Services.Resolve<SiloEntityDefinition>().GetDefaultEntityWithDefaultMoveProvider()
            //));
        }

        protected override void UpdateInterface(int elapsedMilliseconds)
        {
            if (_input.Keyboard.IsPressed(Keys.LeftControl))
            {
                if (_input.Keyboard.IsClicked(Keys.W)) _shell.WriteLine(new Random().Next().ToString());
                if (_input.Keyboard.IsClicked(Keys.E)) _shell.Write(new Random().Next().ToString());
            }

            _shell.Update(elapsedMilliseconds);
        }

        public override void Draw(DrawingContext drawingContext)
        {
            //drawingContext.Draw(_textures["Entities\\north\\north-128"], new Vector2(500, 200));
            _shell.Draw(drawingContext);
        }


        public static void RandRand(int games, int maxMoves, Random rng)
        {
            int p0Wins = 0, p1Wins = 0, timeouts = 0, crashes = 0;
            int totalMoves = 0;

            for (int g = 0; g < games; g++)
            {
                BoardState state = new A16Address().GetInitialState(
                    new SiloEntity(
                        STOLON.Services.Resolve<SiloEntityDefinition>(),
                        STOLON.Services.Resolve<Texture2DCollection>(),
                        STOLON.Services.Resolve<MoveHandlerRegistry>(),
                        new UserMoveProvider(STOLON.Services.Resolve<IInputManager>(), STOLON.Services.Resolve<Kernel>(), STOLON.Services.Resolve<MoveHandlerRegistry>())
                    ),
                    new SiloEntity(
                        STOLON.Services.Resolve<SiloEntityDefinition>(),
                        STOLON.Services.Resolve<Texture2DCollection>(),
                        STOLON.Services.Resolve<MoveHandlerRegistry>(),
                        new NegamaxMoveProvider(STOLON.Services.Resolve<MoveHandlerRegistry>())
                    ));

                try
                {
                    int m = 0;
                    while (!state.IsTerminal(out int winner) && m < maxMoves)
                    {
                        MoveData[] buffer = new MoveData[state.GetMaxMoves()];
                        int n = state.CurrentEntity.GetAvailableMoves(state, buffer);

                        MoveData move = buffer[rng.Next(n)];
                        Entity performer = state.CurrentEntity;
                        state.Apply(STOLON.Services.Resolve<MoveHandlerRegistry>(), move, performer);
                        m++;
                    }

                    totalMoves += m;
                    if (!state.IsTerminal(out int w)) timeouts++;
                    else if (w == 0) p0Wins++; else if (w == 1) p1Wins++;
                }
                catch (Exception ex)
                {
                    crashes++;
                    Console.WriteLine(ex);
                }
            }

            Console.WriteLine($"{games} games: P0 {p0Wins}  P1 {p1Wins}  timeouts {timeouts}  crashes {crashes}  avg len {totalMoves / games}");
        }
    }
}
