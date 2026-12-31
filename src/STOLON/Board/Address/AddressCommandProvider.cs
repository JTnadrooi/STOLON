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
        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly DialogueManager _dialogueManager;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;
        private readonly MoveProviderRegistry _moveProviderRegistry;

        public AddressCommandProvider(
            WindowDependencies windowDeps,
            ITexture2DCollection textures,
            IFont2DCollection fonts,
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
            _input = input;
            _kernel = kernel;
            _dialogueManager = dialogueManager;
            _moveHandlerRegistry = moveHandlerRegistry;
            _moveProviderRegistry = moveProviderRegistry;
        }

        private Address ResolveAddress(string address)
        {
            return _addresses.First(a => a.Id == address);
        }

        private Entity CreateEntity(string id, int playerIndex, Gamemode gamemode)
        {
            MoveProvider moveProvider;
            EntityDefinition entityDefinition = _entityDefinitions.First(d => d.Id == id);
            if (playerIndex == 0 || gamemode == Gamemode.PvP)
            {
                moveProvider = new UserMoveProvider(_input, _kernel, _moveHandlerRegistry);
            }
            else
            {
                moveProvider = entityDefinition.GetDefaultMoveProvider(_moveProviderRegistry);
            }

            return entityDefinition.CreateDefaultEntity(moveProvider);
        }

        private void SetPlayers(InitAddressCommandFlag flag, string? player1, string? player2, Gamemode gamemode)
        {
            if (player1 is not null)
                flag.Player1 = CreateEntity(player1, 0, gamemode);
            if (player2 is not null)
                flag.Player2 = CreateEntity(player2, 1, gamemode);
        }

        [KernelCommand("Sets the target address.", Id = "addr set", Aliases = ["sadr"])]
        public void SetAddress(
            [Option(Id = "addr"), AddressId] string addrId,
            [Option(Aliases = ["p1"]), EntityId] string? player1,
            [Option(Aliases = ["p2"]), EntityId] string? player2,
            [Option(Aliases = ["gm"])] Gamemode gamemode = Gamemode.PvCOM)
        {
            InitAddressCommandFlag flag = _commandManager.SetFlag(new InitAddressCommandFlag(ResolveAddress(addrId)));
            SetPlayers(flag, player1, player2, gamemode);

            if (flag.Player1 is not null || flag.Player2 is not null)
                _shell.WriteLine($"Set target to address '{addrId}' with {flag.Player1?.Definition.Id ?? "NO_SELECT"} (player1) and {flag.Player2?.Definition.Id ?? "NO_SELECT"} (player2).");
            else
                _shell.WriteLine($"Set target to address '{addrId}'.");
        }

        [KernelCommand("Gets the currently active address.", Id = "addr", Aliases = ["adr"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void GetAddress()
        {
            _shell.WriteLine($"Active address: '{((InitAddressCommandFlag)_commandManager.ActiveFlag!).Address}'.");
        }

        [KernelCommand("Adds an entity to a player's selection.", Id = "selc add", Aliases = ["selc"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void AddToSelection(int playerIndex, [EntityId] string? id, Gamemode gamemode = Gamemode.PvCOM)
        {
            int displayIndex = playerIndex;
            playerIndex--;

            InitAddressCommandFlag flag = (InitAddressCommandFlag)_commandManager.ActiveFlag!;

            if (id is null) // for the "selc" without ids "overload"
            {
                _shell.WriteLine(flag.GetPlayer(playerIndex).ToString()!);
                return;
            }

            try
            {
                flag.SetPlayer(playerIndex, CreateEntity(id, playerIndex, gamemode));
            }
            catch (ArgumentException e)
            {
                throw new CommandArgumentException(e.Message);
            }

            _shell.WriteLine($"Added '{id}' to player {displayIndex}'s selection.");
        }

        [KernelCommand("Clears a player's selection, or removes an entity by id.", Id = "selc rm", Aliases = ["dselc"], RequiredFlag = typeof(InitAddressCommandFlag))]
        public void ClearPlayer([Option(Aliases = ["t", "player", "p"])] string target)
        {
            InitAddressCommandFlag flag = (InitAddressCommandFlag)_commandManager.ActiveFlag!;

            if (int.TryParse(target, out int playerNumber))
            {
                if (playerNumber < 1 || playerNumber > 2)
                    throw new CommandArgumentException($"Player index must be 1 or 2 (got {playerNumber}).");

                try
                {
                    flag.SetPlayer(playerNumber - 1, null);
                }
                catch (ArgumentException e)
                {
                    throw new CommandArgumentException(e.Message);
                }

                _shell.WriteLine($"Cleared player {playerNumber}'s selection.");
                return;
            }

            if (flag.Player1?.Definition.Id == target)
            {
                flag.SetPlayer(0, null);
                _shell.WriteLine($"Cleared '{target}' from player 1's selection.");
                return;
            }

            if (flag.Player2?.Definition.Id == target)
            {
                flag.SetPlayer(1, null);
                _shell.WriteLine($"Cleared '{target}' from player 2's selection.");
                return;
            }

            throw new CommandArgumentException($"'{target}' is neither a valid player index (1 or 2) nor an entity in the current selection.");
        }

        [KernelCommand("Initializes the active address and initializes a new address if none is active.", Id = "addr init", Aliases = ["stadr"])]
        public void InitializeAddress(
            [Option(Id = "addr"), AddressId] string? addrId = null,
            [Option(Aliases = ["p1"]), EntityId] string? player1 = null,
            [Option(Aliases = ["p2"]), EntityId] string? player2 = null,
            [Option(Aliases = ["gm"])] Gamemode gamemode = Gamemode.PvCOM)
        {
            InitAddressCommandFlag flag = GetOrCreateActiveAddress(addrId, player1, player2, gamemode);

            if (flag.Player1 is null || flag.Player2 is null)
                throw new CommandException("Cannot initialize address without both players set.");

            if (flag.Player1.GetType() == typeof(SiloEntity))
                throw new CommandException("User-controlled Silo is not supported.");

            _shell.WriteWindow(new BoardWindow(_windowDeps, _shell, _commandManager, _moveHandlerRegistry, _dialogueManager, flag.Address, flag.Player1, flag.Player2));

            _shell.WriteLine($"Initialized address '{flag.Address}' with {flag.Player1.Definition.Id ?? "NO_SELECT"} (player1) and {flag.Player2.Definition.Id ?? "NO_SELECT"} (player2).");
        }

        private InitAddressCommandFlag GetOrCreateActiveAddress(string? addrId, string? player1, string? player2, Gamemode gamemode)
        {
            if (_commandManager.ActiveFlag is InitAddressCommandFlag existing)
            {
                if (addrId is not null && addrId != existing.Address.Id)
                    throw new CommandArgumentException($"An address is already active ('{existing.Address}'). Use 'addr set {addrId}' to switch, or clear the active address first.");

                SetPlayers(existing, player1, player2, gamemode);
                return existing;
            }

            if (addrId is null)
                throw new CommandArgumentException($"Missing argument {nameof(addrId)}. No active address is set.");
            if (player1 is null || player2 is null)
                throw new CommandArgumentException("No active address is set."); // both --p1 and --p2 must be provided to initialize one

            InitAddressCommandFlag created = _commandManager.SetFlag(new InitAddressCommandFlag(ResolveAddress(addrId)));
            SetPlayers(created, player1, player2, gamemode);
            return created;
        }
    }
}