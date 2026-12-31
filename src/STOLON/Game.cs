using Autofac;
using DiscordRPC.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class STOLON : Game
    {
        private readonly IInputManager _input;
        private readonly ITaskHeap _tasks;
        private readonly IConfiguration _config;
        private readonly Lazy<Environment> _environment;
        private readonly Lazy<Shell> _shell;
        private readonly Lazy<IFont2DCollection> _fonts;
        private readonly Lazy<DiscordRichPresence> _drp;
        private readonly Lazy<IEnumerable<IResourceCollection>> _resourceCollections;
        private readonly Lazy<FoliageEngine> _foliageEngine;
        private readonly Lazy<DrawingContext> _drawingContext;

        public Point ScreenDimensions => new Point(AspectRatioX * _screenResModifier, AspectRatioY * _screenResModifier);
        public Point ScreenCenter => new Point(VWidth / 2, VHeight / 2);
        public float ScreenScale { get; private set; }
        public int ElapsedMs { get; private set; }

        public GraphicsDeviceManager GraphicsDeviceManager => _graphics;

        private Foliage? _topFoliage;
        private GraphicsDeviceManager _graphics;
        private int _screenResModifier;
        private Point _oldWindowSize;

        public STOLON(
            IInputManager input,
            ITaskHeap tasks,
            IConfiguration config,
            Lazy<Environment> environment,
            Lazy<DiscordRichPresence> drp,
            Lazy<Shell> shell,
            Lazy<IFont2DCollection> fonts,
            Lazy<IEnumerable<IResourceCollection>> resourceCollections,
            Lazy<FoliageEngine> foliageEngine,
            Lazy<DrawingContext> drawingContext)
        {
            _input = input;
            _tasks = tasks;
            _config = config;
            _environment = environment;
            _shell = shell;
            _fonts = fonts;
            _drp = drp;
            _resourceCollections = resourceCollections;
            _foliageEngine = foliageEngine;
            _drawingContext = drawingContext;

            _instance = this;

            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = string.Empty; // heh
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            _drp.Value.Initialize();

            _oldWindowSize = new Point(Window.ClientBounds.Width, Window.ClientBounds.Height);

            _screenResModifier = 57;

            _graphics.PreferredBackBufferWidth = ScreenDimensions.X;
            _graphics.PreferredBackBufferHeight = ScreenDimensions.Y;
            _graphics.GraphicsDevice.PresentationParameters.MultiSampleCount = 0;
            _graphics.GraphicsDevice.SamplerStates[0] = SamplerState.PointClamp;
            Window.AllowUserResizing = true;
            _graphics.ApplyChanges();


            Window.ClientSizeChanged += Window_ClientSizeChanged;
            base.Initialize();
        }

        private void Window_ClientSizeChanged(object? sender, EventArgs e)
        {
            Window.ClientSizeChanged -= Window_ClientSizeChanged;

            int newWidth = Window.ClientBounds.Width;
            int newHeight = Window.ClientBounds.Height;

            if (newWidth != _oldWindowSize.X)
            {
                _graphics.PreferredBackBufferWidth = newWidth;
                _graphics.PreferredBackBufferHeight = (int)(newWidth / AspectRatioFloat);
            }
            else if (newHeight != _oldWindowSize.Y)
            {
                _graphics.PreferredBackBufferWidth = (int)(newHeight * AspectRatioFloat);
                _graphics.PreferredBackBufferHeight = newHeight;
            }

            _graphics.ApplyChanges();

            _oldWindowSize = new Point(Window.ClientBounds.Width, Window.ClientBounds.Height);
            ScreenScale = (GraphicsDevice.Viewport.Bounds.Size.Y / (float)VHeight);
            _screenResModifier = (int)(VirtualResModifier * ScreenScale);

            _drawingContext.Value.UpdateResolution();
            Window.ClientSizeChanged += Window_ClientSizeChanged;
        }

        public void GoFullscreen()
        {
            if (_graphics.IsFullScreen) SetBackBufferSize(new Point(VWidth, VHeight));
            else
            {
                SetBackBufferSize(new Point(GraphicsDevice.DisplayMode.Width, GraphicsDevice.DisplayMode.Height));
                _graphics.ApplyChanges();
            }
            _graphics.ToggleFullScreen();
            _graphics.ApplyChanges();
        }

        public void OpenGameFolder()
        {
            Process.Start("explorer.exe", System.Environment.CurrentDirectory);
        }

        public Rectangle GetVirtualBounds() => new Rectangle(Point.Zero, GetVirtualDimensions());
        public Point GetVirtualDimensions() => new Point(VWidth, VHeight);

        private void SetBackBufferSize(Point size)
        {
            _graphics.PreferredBackBufferWidth = size.X;
            _graphics.PreferredBackBufferHeight = size.Y;
        }

        protected override void LoadContent()
        {
            Logging.Log(">[s]loading stolon content");

            int loadCount = 0;
            foreach (IResourceCollection resourceCollection in _resourceCollections.Value)
            {
                if (resourceCollection.IsLoaded) continue;

                resourceCollection.LoadResources();
                loadCount++;
            }

            _environment.Value.Initialize();
            _topFoliage = new Foliage(_foliageEngine.Value, Line.CreateHorizontal(0, STOLON.VWidth, STOLON.VHeight), maxReachFunction: f => (int)(f * STOLON.VHeight + 20), drawCorners: true);

            bool silenceConsole = !_config.GetBool("debug.log.enable");
            if (silenceConsole) Logging.Log("console will be silenced.");
            Logging.Silent = silenceConsole;

            base.LoadContent();
            Logging.Success();
        }

        protected override void UnloadContent()
        {
            MediaPlayer.Stop();

            base.UnloadContent();
        }

        protected override void Update(GameTime gameTime)
        {
            int elapsedMilliseconds = gameTime.ElapsedGameTime.Milliseconds;
            ElapsedMs += elapsedMilliseconds;

            if (IsActive)
            {
                ScreenScale = GraphicsDevice.Viewport.Bounds.Size.Y / (float)VHeight;
                _screenResModifier = (int)(VirtualResModifier * ScreenScale);

                _input.Update(elapsedMilliseconds);
                _tasks.Update(elapsedMilliseconds);
                _environment.Value.Update(elapsedMilliseconds);

                _input.PostUpdate(elapsedMilliseconds);

                if (_input.Keyboard.IsPressed(Keys.LeftControl) && !_shell.Value.IsTyping)
                {
                    if (_input.Keyboard.IsClicked(Keys.F)) GoFullscreen();
                    if (_input.Keyboard.IsClicked(Keys.O)) OpenGameFolder();
                    if (_input.Keyboard.IsClicked(Keys.S)) _drawingContext.Value.Screenshot(_input.Keyboard.IsPressed(Keys.LeftShift));
                }
            }
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            if (IsActive)
            {
                _drawingContext.Value.BeginScene();

                _environment.Value.Draw(_drawingContext.Value);
                _drawingContext.Value.DrawString(_fonts.Value.Medium, Version, new Vector2(VWidth / 2 - _fonts.Value.Medium.FastMeasure(Version).X / 2, 500));
                _drawingContext.Value.DrawRectangle(STOLON.Instance.GetVirtualBounds(), Color.White, 1);
                _topFoliage!.Draw(_drawingContext.Value);

                _drawingContext.Value.EndScene();
            }

            base.Draw(gameTime);
        }

        public static readonly Rectangle Bounds = new Rectangle(0, 0, VWidth, VHeight);
        public static Color Color1 => new Color(242, 251, 235); // #f2fbeb
        public static Color Color2 => new Color(23, 18, 25); // #171219
        public static string Version { get; } = File.ReadAllText(".version");
        public static bool IsInitiated => _instance is not null;
        public static STOLON Instance => _instance ?? throw new InvalidOperationException("STOLON is not initiated.");
        public static ReadOnlyCollection<string> SplashTexts { get; } = new ReadOnlyCollection<string>([
                "The center rows are most valueable.", // fact, the tiles in them have the most posibilies.
                "CENTER, ROWS, VALUABLE.",
                "They are stingers.", // Thetalore Fax(char) reference.
                "If you listen very closely you can hear the main theme.",
                "If you listen very closely you can hear the sound effects.",
                "Listed twice.",
                "Goldsilk hates the player.",
                "Good luck.",
                "For Them, Light.", // Thetalore reference.
                "There,", // Thetalore reference.
                "All colors, Her.", // Thetalore Nue reference. (yeah i like these kind of sentences)
                "\"What even is a Stolon?\"", // stolons are some sort of tree "root". 
                "The chance of getting this message is quite low.",
                "Fax as in the machine.", // fax (thetalore char) reference.
                "Seems vacant..", // inside joke around the word "vacant".
                "You are week, I am month.", // meme reference.
                "Welcome.",
                "Galore.", // fav word.
                "Simply Rendering,",
                "The Stolons brace themselfs..", // Motorstorm reference.
                "VWS cares not.",
                "elevenhundredthousand.",
                "The comfort of finity.", // Antics (lanpi) reference
                "Index is jealous.",
                "\"Its funny. You.\"", // Efvour talks like this.
                "Seven-eyed wonders.", // Cenci reference.
                "Antartica is not the answer.", // random meme about people going to antartica as escape from life for some reason.
                "Alloclassified.", // Alloclasse reference. (STOLON character)
                "Envi states but doesn't inform.", // im trying to make envi helpfull...
                "A vague sense of purpose.",
                "The stolons seem reluctant.",
                "You have been Noticed.",
                "I put that there.",
                "FLORA.",
                "The rest of your life is probably a loooong time..",
        ]);

        private static STOLON? _instance;
        private static IContainer? _services;

        public new static IContainer Services
        {
            get => _services ?? throw new InvalidOperationException("Services is not set.");
            set
            {
                if (_services is not null) throw new InvalidOperationException("Container can only be set once.");
                _services = value;
            }
        }

        static STOLON()
        {
            Logging.Initialize(new RichLogger() { Silent = false });
        }

        public static string GetSplashText() => GetSplashText(out _);
        public static string GetSplashText(out int chosenIndex)
        {
            chosenIndex = new Random().Next(0, SplashTexts.Count);

            return SplashTexts[chosenIndex];
        }

        public const int VWidth = AspectRatioX * VirtualResModifier;
        public const int VHeight = AspectRatioY * VirtualResModifier;
        public const int AspectRatioX = 16;
        public const int AspectRatioY = 9;
        public const int VirtualResModifier = 57;
        public const float AspectRatioFloat = AspectRatioX / (float)AspectRatioY;
    }
}
