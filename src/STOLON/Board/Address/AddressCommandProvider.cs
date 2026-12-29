using AsitLib.CommandLine;

namespace STOLON
{
    public class AddressCommandProvider : CommandProvider
    {
        private readonly CommandManager _commandManager;
        private readonly Shell _shell;
        private readonly EntityDefinition[] _entityDefinitions;
        private readonly Address[] _addresses;
        private readonly WindowDependencies _windowDeps;
        private readonly ITexture2DCollection _textures;
        private readonly IFont2DCollection _fonts;
        private readonly ILogger _logger;
        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly DialogueManager _dialogueManager;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;
        private readonly MoveProviderRegistry _moveProviderRegistry;

        public AddressCommandProvider(
            WindowDependencies windowDeps,
            ITexture2DCollection textures,
            IFont2DCollection fonts,
            ILogger logger,
            IInputManager input,
            CommandManager commandManager,
            Shell shell,
            Kernel kernel,
            MoveHandlerRegistry moveHandlerRegistry,
            MoveProviderRegistry moveProviderRegistry,
            DialogueManager dialogueManager,
            EntityDefinition[] entityDefinitions,
            Address[] addresses) : base("addr")
        {
            _commandManager = commandManager;
            _shell = shell;
            _entityDefinitions = entityDefinitions;
            _addresses = addresses;
            _windowDeps = windowDeps;
            _textures = textures;
            _fonts = fonts;
            _logger = logger;
            _input = input;
            _kernel = kernel;
            _dialogueManager = dialogueManager;
            _moveHandlerRegistry = moveHandlerRegistry;
            _moveProviderRegistry = moveProviderRegistry;
        }

        private Address GetAddress(string address)
        {
            return _addresses.First(a => a.Id == address);
        }

        private Entity GetEntity(string id, int index, Gamemode gamemode)
        {
            MoveProvider moveProvider;
            EntityDefinition entityDefinition = _entityDefinitions.First(d => d.Id == id);
            if (index == 0 || gamemode == Gamemode.PvP)
            {
                moveProvider = new UserMoveProvider(_input, _kernel, _moveHandlerRegistry);
                Console.WriteLine("A");
            }
            else
            {
                moveProvider = entityDefinition.GetDefaultMoveProvider(_moveProviderRegistry);
            }

            return entityDefinition.GetDefaultEntity(moveProvider);
        }

        [KernelCommand("Set the target adress.", Id = "addr set", Aliases = ["sadr"])]
        public void SetAddress([Option(Id = "addr"), AddressId] string addrId, [Option(Aliases = ["p1"]), EntityId] string? player1, [Option(Aliases = ["p2"]), EntityId] string? player2, [Option(Aliases = ["gm"])] Gamemode gamemode = Gamemode.PvCOM)
        {
            InitAddressCommandFlag flag = _commandManager.SetFlag(new InitAddressCommandFlag(GetAddress(addrId)));

            Console.WriteLine(gamemode);

            if (player1 is not null)
            {
                flag.Player1 = GetEntity(player1, 0, gamemode);
            }
            if (player2 is not null)
            {
                flag.Player2 = GetEntity(player2, 1, gamemode);
            }

            if (player1 is not null || player2 is not null)
                _shell.WriteLine($"Set target to address '{addrId}' with {flag.Player1.Definition.Id ?? "NO_SELECT"} (player1) and {flag.Player2.Definition.Id ?? "NO_SELECT"} (player2).");
            else
                _shell.WriteLine($"Set target to address '{addrId}'.");
        }

        [KernelCommand("Gets the currently active address.", Id = "addr", Aliases = ["adr"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void GetAddress()
        {
            _shell.WriteLine($"Active address: '{((InitAddressCommandFlag)_commandManager.ActiveFlag!).Address}'.");
        }

        [KernelCommand("Add entities to the selection.", Id = "selc add", Aliases = ["selc"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void AddToSelection(int playerIndex, [EntityId] string? id, Gamemode gamemode = Gamemode.PvCOM)
        {
            playerIndex--;

            InitAddressCommandFlag flag = (InitAddressCommandFlag)_commandManager.ActiveFlag!;

            if (id is null) // for the "selc" without ids "overload"
            {
                _shell.WriteLine(flag.GetPlayer(playerIndex).ToString()!);

                return;
            }

            try
            {
                flag.SetPlayer(playerIndex, GetEntity(id, playerIndex, gamemode));
            }
            catch (ArgumentException e)
            {
                throw new CommandArgumentException(e.Message);
            }

            _shell.WriteLine($"Added '{id}' to player {playerIndex}'s selection.");
        }

        [KernelCommand("Removes entities from the selection.", Id = "selc rm", Aliases = ["dselc"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void ClearPlayer([Option(Aliases = ["player", "p"])] int playerIndex)
        {
            playerIndex--;

            InitAddressCommandFlag flag = (InitAddressCommandFlag)_commandManager.ActiveFlag!;

            try
            {
                flag.SetPlayer(playerIndex, null);
            }
            catch (ArgumentException e)
            {
                throw new CommandArgumentException(e.Message);
            }

            _shell.WriteLine($"Cleared player {playerIndex}'s selection.");
        }

        [KernelCommand("Initializes an address.", Id = "addr init", Aliases = ["stadr"])]
        public void InitializeAddress([Option(Id = "addr"), AddressId] string? addrId, [Option(Aliases = ["p1"]), EntityId] string? player1, [Option(Aliases = ["p2"]), EntityId] string? player2, [Option(Aliases = ["gm"])] Gamemode gamemode = Gamemode.PvCOM)
        {
            if (_commandManager.ActiveFlag is not InitAddressCommandFlag flag)
            {
                if (addrId is null)
                {
                    throw new CommandArgumentException($"Missing argument {nameof(addrId)}."); // replace with helper method when I add them to AsitLib.
                }

                flag = _commandManager.SetFlag(new InitAddressCommandFlag(GetAddress(addrId)));
            }

            if (player1 is not null)
            {
                flag.Player1 = GetEntity(player1, 0, gamemode);
            }
            if (player2 is not null)
            {
                flag.Player2 = GetEntity(player2, 1, gamemode);
            }

            if (flag.Player1 is null || flag.Player2 is null)
            {
                throw new CommandException("Cannot initialize address without both players set.");
            }

            _shell.WriteWindow(new BoardWindow(_windowDeps, _logger, _shell, _commandManager, _moveHandlerRegistry, _dialogueManager, flag.Address, flag.Player1, flag.Player2));

            _shell.WriteLine($"Initialized address '{flag.Address}' with {flag.Player1.Definition.Id ?? "NO_SELECT"} (player1) and {flag.Player2.Definition.Id ?? "NO_SELECT"} (player2).");
        }
    }
}
