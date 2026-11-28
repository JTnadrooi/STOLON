using AsitLib.CommandLine;
using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace STOLON
{
    public class AutocompleteHelper
    {
        private CommandManager _commandManager;
        private Address[] _addresses;
        private EntityDefinition[] _entityDefinitions;

        /// <summary>
        /// Candidates that match at the start of the input.
        /// </summary>
        public string[] InitialCompletionCandidates { get; set; } = Array.Empty<string>();

        private readonly Dictionary<string, string[][]> _parameterCandidatesByCommandId = new Dictionary<string, string[][]>(StringComparer.Ordinal);

        public AutocompleteHelper(CommandManager commandManager, EntityDefinition[] entityDefinitions, Address[] addresses)
        {
            _commandManager = commandManager;
            _addresses = addresses;
            _entityDefinitions = entityDefinitions;
        }

        public void BuildCandidates()
        {
            InitialCompletionCandidates = _commandManager.Engine.UniqueCommands.Values
                .SelectMany(c => c.Ids)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            _parameterCandidatesByCommandId.Clear();

            foreach (CommandInfo command in _commandManager.Engine.UniqueCommands.Values)
            {
                if (command is not MethodCommandInfo methodCommand)
                    continue;

                ParameterInfo[] parameters = methodCommand.MethodInfo.GetParameters();
                string[][] perParam = new string[parameters.Length][];
                for (int i = 0; i < parameters.Length; i++)
                    perParam[i] = GetCandidatesForParameter(parameters[i]).ToArray();

                foreach (string id in command.Ids)
                    _parameterCandidatesByCommandId[id] = perParam;
            }
        }

        protected virtual IEnumerable<string> GetCandidatesForParameter(ParameterInfo parameter)
        {
            if (parameter.ParameterType == typeof(bool)) return ["true", "false"];
            if (parameter.ParameterType.IsEnum) return Enum.GetNames(parameter.ParameterType);
            if (parameter.GetCustomAttribute<EntityIdAttribute>() is not null) return _entityDefinitions.Select(ed => ed.Id);
            if (parameter.GetCustomAttribute<AddressIdAttribute>() is not null) return _addresses.Select(a => a.Id);
            return Array.Empty<string>();
        }

        /// <summary>
        /// Returns up to <paramref name="maxCount"/> of the best completions for <paramref name="input"/>, most relevant first.
        /// </summary>
        public string[] GetBestCandidates(string input, int maxCount)
        {
            if (maxCount <= 0)
                return Array.Empty<string>();

            List<(string Completion, int Priority, int AddedLength)> matches = new List<(string Completion, int Priority, int AddedLength)>();

            // prefix matches (command IDs), the trailing space is added here
            matches.AddRange(
                InitialCompletionCandidates
                    .Where(commandId =>
                        !string.IsNullOrEmpty(commandId) &&
                        commandId.StartsWith(input, StringComparison.Ordinal))
                    .Select(commandId =>
                    {
                        string completion = commandId + " ";
                        return (completion, Priority: 0, AddedLength: completion.Length - input.Length);
                    }));

            // parameter matches (only for the identified command / position)
            AddParameterMatches(input, ref matches);

            return matches
                .OrderBy(m => m.Priority)
                .ThenBy(m => m.AddedLength)
                .ThenBy(m => m.Completion, StringComparer.Ordinal)
                .Select(m => m.Completion)
                .Distinct(StringComparer.Ordinal)
                .Take(maxCount)
                .ToArray();
        }

        private void AddParameterMatches(string input, ref List<(string Completion, int Priority, int AddedLength)> matches)
        {
            if (input.Length == 0)
                return;

            bool endsWithWhitespace = char.IsWhiteSpace(input[^1]);
            string[] tokens = ParseHelpers.GetTokens(input);

            if (tokens.Length == 0)
                return;

            // longest registered command ID whose tokens prefix the input tokens
            string? bestId = null;
            int bestIdTokenCount = 0;

            foreach (string id in _parameterCandidatesByCommandId.Keys)
            {
                string[] idTokens = ParseHelpers.GetTokens(id);
                if (idTokens.Length == 0 || idTokens.Length > tokens.Length || idTokens.Length <= bestIdTokenCount)
                    continue;

                if (!idTokens.SequenceEqual(tokens.Take(idTokens.Length), StringComparer.Ordinal))
                    continue;

                bestId = id;
                bestIdTokenCount = idTokens.Length;
            }

            if (bestId is null || !_commandManager.Engine.Commands.TryGetValue(bestId, out CommandInfo? commandInfo))
                return;

            string[][] perParam = _parameterCandidatesByCommandId[bestId];
            OptionInfo[] options = commandInfo.GetOptions();

            int completeCount = endsWithWhitespace ? tokens.Length : tokens.Length - 1;
            string partial = endsWithWhitespace ? string.Empty : tokens[^1];
            int prefixLength = input.Length - partial.Length;

            // walk the already-complete tokens (all but the one being typed) and figure out which parameter slot its are sitting on
            // ArgumentTarget/IsMatchFor mirror the same rules CommandEngine.Parse uses, so named parameters are recognised
            int positionalIndex = 0;
            int activeNamedParam = -1;
            bool namedParamsEnded = false;

            for (int i = bestIdTokenCount; i < completeCount; i++)
            {
                string token = tokens[i];

                if (!namedParamsEnded && token == "--")
                {
                    namedParamsEnded = true;
                    continue;
                }

                if (!namedParamsEnded && token.Length > 1 && token[0] == '-')
                {
                    ArgumentTarget? target = TryCreateArgumentTarget(token);
                    if (target is not null)
                    {
                        int matchedIndex = Enumerable.Range(0, options.Length).FirstOrDefault(j => target.Value.IsMatchFor(options[j], j), -1);
                        if (matchedIndex >= 0)
                        {
                            activeNamedParam = matchedIndex;
                            continue;
                        }
                    }
                }

                // value token: closes a pending named-param value, or advances the positional index
                if (activeNamedParam >= 0) activeNamedParam = -1;
                else positionalIndex++;
            }

            // the token being typed is a named-parameter name, complete from the option IDs
            if (partial.StartsWith('-'))
            {
                foreach (OptionInfo option in options)
                {
                    foreach (string optionId in option.Ids)
                    {
                        if (string.IsNullOrEmpty(optionId))
                            continue;

                        string formatted = optionId.Length == 1 ? "-" + optionId : "--" + optionId;
                        if (!formatted.StartsWith(partial, StringComparison.Ordinal)) continue;
                        if (formatted.Length == partial.Length) continue;

                        matches.Add((
                            input.Substring(0, prefixLength) + formatted,
                            Priority: 1,
                            AddedLength: formatted.Length - partial.Length));
                    }
                }
                return;
            }

            // otherwise completing a parameter value (for the currently open named parameter, or for the next positional slot)
            int paramIndex = activeNamedParam >= 0 ? activeNamedParam : positionalIndex;
            if (paramIndex < 0 || paramIndex >= perParam.Length)
                return;

            string[] candidates = perParam[paramIndex];
            if (candidates.Length == 0)
                return;

            matches.AddRange(
                candidates
                    .Where(candidate =>
                        !string.IsNullOrEmpty(candidate) &&
                        candidate.Length > partial.Length &&
                        candidate.StartsWith(partial, StringComparison.Ordinal))
                    .Select(candidate => (
                        Completion: input[..prefixLength] + candidate,
                        Priority: 1,
                        AddedLength: candidate.Length - partial.Length)));
        }

        private static ArgumentTarget? TryCreateArgumentTarget(string token)
        {
            try { return new ArgumentTarget(token); }
            catch (ArgumentException) { return null; }
        }
    }

    [Dependency(ServiceLifetime.Singleton)]
    public sealed class Shell : IComponent
    {
        private readonly IRichLogger _logger;
        private readonly IFont2DCollection _fonts;
        private readonly ITexture2DCollection _textures;
        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly CommandManager _commandManager;
        private readonly FoliageEngine _foliageEngine;

        private readonly WindowDependencies _windowDeps;

        private readonly List<ShellRegion> _regions;
        internal IReadOnlyList<ShellRegion> Regions => _regions;

        public bool HasInputLine
        {
            get => EnsureLastRegionIsTextRegion().HasInputLine;
            set => EnsureLastRegionIsTextRegion().HasInputLine = value;
        }

        public Font2D Font { get; }

        /// <summary>
        /// Gets whether the user is currently typing on a <see cref="TextShellRegion"/>.
        /// </summary>
        public bool IsTyping => _typingRegion is not null;

        private readonly Vector2 _regionOrigin;
        private int _scrollAmount;
        private int _maxScrollAmount;

        private TextShellRegion? _typingRegion;
        private bool _stickToBottom = true;

        private AutocompleteHelper _autocompleteHelper;

        private Listbox _completionListbox;

        public const int RegionClearance = 5;
        public const int CursorHeight = 8; // size of cursor texture, cursor in texture is one pixel shorter

        public Shell(IRichLogger logger,
            ITexture2DCollection textures,
            IFont2DCollection fonts,
            IInputManager input,
            Kernel kernel,
            CommandManager commandManager,
            FoliageEngine foliageEngine,
            EntityDefinition[] entityDefinitions,
            Address[] addresses)
        {
            _logger = logger;
            _fonts = fonts;
            _input = input;
            _textures = textures;
            _kernel = kernel;
            _commandManager = commandManager;
            _foliageEngine = foliageEngine;

            _windowDeps = new WindowDependencies()
            {
                FoliageEngine = foliageEngine,
                Fonts = fonts,
                Input = input,
                Kernel = kernel,
                Textures = textures
            };

            _completionListbox = new ClickableListbox(input, fonts.Medium)
            {
                OnClick = (s) =>
                {
                    //_completionListbox.ClearLines();
                    //Console.WriteLine(s);
                }
            };

            _autocompleteHelper = new AutocompleteHelper(commandManager, entityDefinitions, addresses);

            _regions = new List<ShellRegion>();
            _regionOrigin = new Vector2(10, 0);

            STOLON.Instance.Window.KeyDown += OnKeyDown;
            STOLON.Instance.Window.TextInput += OnTextInput;

            Font = fonts.Medium;
        }

        internal void Initialize() // cannot be done in ctor as the commandengine doesn't have the stolon commands registered yet
        {
            _autocompleteHelper.BuildCandidates();
        }

        private TextShellRegion EnsureLastRegionIsTextRegion()
            => EnsureLastRegionIs<TextShellRegion>(() => new TextShellRegion(this, _commandManager, _logger, Font, _input, _textures));

        private TRegion EnsureLastRegionIs<TRegion>(Func<TRegion> regionFactory) where TRegion : TextShellRegion
        {
            if (_regions.LastOrDefault() is TRegion t) return t;
            else
            {
                TRegion newRegion = regionFactory.Invoke();

                WriteRegion(newRegion);

                return newRegion;
            }
        }

        private bool TryGetCursor([NotNullWhen(true)] out TextPosition? cursor)
        {
            TextPosition? result = null;

            foreach (ShellRegion region in _regions)
            {
                if (region is TextShellRegion textRegion)
                {
                    if (textRegion.Cursor is not null)
                    {
                        Debug.Assert(!result.HasValue, "Cursor cannot be on multiple textregion's at once.");

                        result = textRegion.Cursor;
                    }
                }
            }

            if (result.HasValue)
            {
                cursor = result.Value;
                return true;
            }

            cursor = null;
            return false;
        }

        //internal ShellRegion GetRegionUnderMouse()
        //{

        //}

        internal void UpdateRegionPositions(bool inUpdate)
        {
            float y = STOLON.VHeight - RegionClearance + _scrollAmount;

            foreach (ShellRegion r in _regions)
            {
                y -= r.Height + RegionClearance;
                r.Position = new Vector2(_regionOrigin.X, y);
                y += r.VerticalOverlap;
            }
        }

        /// <summary>
        /// Called by a <see cref="TextShellRegion"/> whenever its <see cref="TextShellRegion.Cursor"/> changes.
        /// </summary>
        internal void NotifyCursorChanged(TextShellRegion region, bool hasCursor)
        {
            if (hasCursor)
                _typingRegion = region;
            else if (ReferenceEquals(_typingRegion, region))
                _typingRegion = null;
        }

        #region INPUT_EVENTS

        private void OnKeyDown(object? sender, InputKeyEventArgs e)
        {
            if (!IsTyping || _completionListbox.Lines.Count == 0) return;

            switch (e.Key)
            {
                case Keys.Up:
                    if (_completionListbox.HighlightedLineIndex == -1)
                    {
                        _completionListbox.HighlightedLineIndex = _completionListbox.Lines.Count - 1;
                    }
                    else if (_completionListbox.HighlightedLineIndex == 0)
                    {
                        _completionListbox.HighlightedLineIndex = _completionListbox.Lines.Count - 1;
                    }
                    else _completionListbox.HighlightedLineIndex--;
                    break;
                case Keys.Down:
                    if (_completionListbox.HighlightedLineIndex == -1)
                    {
                        _completionListbox.HighlightedLineIndex = 0;
                    }
                    else if (_completionListbox.HighlightedLineIndex == _completionListbox.Lines.Count - 1)
                    {
                        _completionListbox.HighlightedLineIndex = 0;
                    }
                    else _completionListbox.HighlightedLineIndex++;
                    break;
                default: return;
            }
        }

        private void OnTextInput(object? sender, TextInputEventArgs e)
        {
            if (!IsTyping) return;

            switch (e.Character)
            {
                case '\t':
                    if (_completionListbox.HighlightedLineIndex != -1)
                    {
                        string input = ((TextShellRegion)_regions.Last()).GetInput();
                        string toInput = _completionListbox.Lines[_completionListbox.HighlightedLineIndex][input.Length..];
                        Input(toInput);
                        if (_completionListbox.Lines.Count == 1)
                        {
                            _completionListbox.HighlightedLineIndex = 0;
                        }
                        else if (_completionListbox.Lines.Count > 1)
                        {
                            _completionListbox.HighlightedLineIndex = 1;
                        }
                    }
                    break;
                default:
                    break;
            }
        }

        #endregion

        public void Update(int elapsedMilliseconds)
        {
            foreach (ShellRegion region in _regions)
                region.Update(elapsedMilliseconds);

            bool isResizing = Regions.Any(r =>
                r is WindowShellRegion wsr && !wsr.IsWindowClosed && wsr.Window.IsResizing);

            if (!isResizing)
            {
                _scrollAmount -= _input.Mouse.ScrollDelta / 3;
                int max = GetMaxScrollAmount();
                _scrollAmount = Math.Clamp(_scrollAmount, 0, max);
                _stickToBottom = _scrollAmount == max;
            }

            if (_regions.Last() is TextShellRegion textShellRegion && IsTyping)
            {
                _completionListbox.Position = textShellRegion.GetCursorScreenPos() + new Vector2(0, _fonts.Medium.Dimensions.Y);

                string input = textShellRegion.GetInput();

                if (input.Length > 0)
                {
                    _completionListbox.SetLines(_autocompleteHelper.GetBestCandidates(input, 5));
                }
                else _completionListbox.ClearLines();
            }
            else
            {
                _completionListbox.ClearLines();
            }
            if (_completionListbox.Lines.Count > 0 && _completionListbox.HighlightedLineIndex == -1)
            {
                _completionListbox.HighlightedLineIndex = 0;
            }
            _completionListbox.Update(elapsedMilliseconds);

            UpdateRegionPositions(true);

            foreach (ShellRegion region in _regions)
                region.PostUpdate();
        }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.RegisterDraw(this, STOLON.Bounds);

            foreach (ShellRegion region in _regions)
            {
                region.Draw(drawingContext);
            }

            foreach (ShellRegion region in _regions)
            {
                region.PostDraw(drawingContext);
            }

            _completionListbox.Draw(drawingContext);
            if (_completionListbox.Lines.Count > 0)
            {
                drawingContext.DrawPoint(_completionListbox.Position);
            }
        }

        private bool IsLastSectionAcceptingInput()
        {
            if (_regions.Count == 0) return false;
            switch (_regions[^1])
            {
                case TextShellRegion textRegion:
                    return textRegion.HasInputLine;
                default:
                    return false;
            }
        }

        public void Write(string str) => EnsureLastRegionIsTextRegion().Write(str);

        public ShellRegion WriteTexture(Texture2D texture, bool directEmbed = false)
        {
            if (directEmbed)
            {
                return WriteRegion(new TextureShellRegion(this, texture));
            }
            else
            {
                return WriteWindow(new TextureWindow(_windowDeps, texture)
                {
                    IsDrawnByKernel = false,
                });
            }
        }

        public WindowShellRegion WriteEntityDefinition(EntityDefinition entityDefinition)
        {
            return WriteWindow(new TextureWindow(_windowDeps, entityDefinition)
            {
                IsDrawnByKernel = false,
            });
        }

        public WindowShellRegion WriteWindow(Window window)
        {
            return WriteRegion(new WindowShellRegion(this, _kernel, _textures, _fonts, window));
        }

        public TShellRegion WriteRegion<TShellRegion>(TShellRegion region) where TShellRegion : ShellRegion
        {
            bool reAddInputLine = false;
            bool isCursorPostText = false;

            if (IsLastSectionAcceptingInput())
            {
                isCursorPostText = (_regions[^1] as TextShellRegion).Cursor?.IsPostText ?? false;
                (_regions[^1] as TextShellRegion).HasInputLine = false;
                reAddInputLine = true;
            }

            _regions.Add(region);

            if (reAddInputLine)
            {
                HasInputLine = true;

                if (isCursorPostText)
                    (_regions[^1] as TextShellRegion).Cursor = TextPosition.GetPostText((TextShellRegion)_regions[^1]);
            }

            return region;
        }

        public void WriteLine(string str) => EnsureLastRegionIsTextRegion().WriteLine(str);

        public void Input(string str) => EnsureLastRegionIsTextRegion().Input(str);

        /// <summary>
        /// Scrolls the content to the specified position.
        /// </summary>
        /// <param name="scrollAmount">The scroll position, in pixels. The value is automatically clamped between 0 and the maximum scroll range.</param>
        public void ScrollTo(int scrollAmount)
        {
            int max = GetMaxScrollAmount();
            _scrollAmount = Math.Clamp(scrollAmount, 0, max);
            _stickToBottom = _scrollAmount == max;

            UpdateRegionPositions(false);
        }

        public void Command(string command) => TryCommand(command, out _, out _);
        public bool TryCommand(string command, [NotNullWhen(true)] out CommandResult? result, [NotNullWhen(false)] out CommandException? commandException)
        {
            TextShellRegion textRegion = EnsureLastRegionIsTextRegion();
            textRegion.ClearInput();
            textRegion.Input(command);
            command = textRegion.GetInputAsProcessing();
            return _commandManager.TryExecute(command, out result, out commandException);
        }

        public int GetMaxScrollAmount()
        {
            int max = 16;
            foreach (ShellRegion r in _regions)
            {
                max += r.Height + RegionClearance;
                max -= r.VerticalOverlap;
            }
            max -= STOLON.VHeight;
            return Math.Max(max, 0);
        }

        /// <summary>
        /// Re-clamps the current scroll position after content size changes and auto-scrolls to the bottom if the user was already there.
        /// </summary>
        public void RefreshScrollAmount()
        {
            int max = GetMaxScrollAmount();
            _scrollAmount = Math.Clamp(_scrollAmount, 0, max);
            if (_stickToBottom)
                _scrollAmount = max;
        }
    }
}
