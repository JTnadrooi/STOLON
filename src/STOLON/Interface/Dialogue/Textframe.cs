using Betwixt;

namespace STOLON
{
    public class Textframe : IComponent
    {
        private struct DialogueDrawArgs
        {
            public DialogueEntry Source { get; }
            public int[] MSPerCharacterMap { get; }
            public DialogueDrawArgs(DialogueEntry source, int[] timeMap)
            {
                Source = source;
                MSPerCharacterMap = timeMap;
            }

            public static DialogueDrawArgs FromInfo(DialogueEntry info)
            {
                return new DialogueDrawArgs(info, new int[info.Text.Length].Select((item, i) => info.Text[i] switch
                {
                    '.' => Textframe.MsPerCharacter * 3,
                    '?' => Textframe.MsPerCharacter * 3,
                    _ => Textframe.MsPerCharacter,
                }).ToArray());
            }
        }

        private readonly IRichLogger _logger;
        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;

        private bool _hide;
        public bool Hide
        {
            get => _hide;
            set => _hide = value;
        }

        private Rectangle _bounds;
        public Rectangle Bounds => _bounds;

        private Rectangle _hitbox;
        public Rectangle Hitbox => _hitbox;

        private bool _isShowingDialogue; // other name: shouldFrameMoveUp
        /// <summary>
        /// Gets if dialogue is currently shown.
        /// </summary>
        public bool IsShowingDialogue => _isShowingDialogue;

        private int _msSinceLastChar;
        private int _charsRead;
        private int _postTimeRead;

        private float _dialogueShowCoefficient;
        private bool _isAwaitingMouseDialogueHover;
        private bool _dialogueDismissed;

        private Queue<DialogueEntry> _dialogueQueue = new Queue<DialogueEntry>();
        private DialogueEntry? _currentDialogue;
        private DialogueDrawArgs? _currentDialogueDrawArgs;

        private Font2D _font;
        private Point _dialogueTextPos;
        private string _toDrawDialogueText = string.Empty;
        private Point _providerTextPos;
        private float _providerTextScaleCoefficient;
        private Tweener<float>? _providerTextSizeTweener;

        public const int MsPerCharacter = 75;

        public const int BoxWidth = 384;
        public const int BoxHeight = 96;
        public const int BoxOffsetY = 10;

        //public const int PostReadTimeMs = 1500;
        public const int PostEntryMs = MsPerCharacter * 10; // how long the dialogue stagnates after a single entry finished
        public const int PostDialogueMs = 1500; // how long the textframe will stay up before going down after ALL dialogue has finished

        public Textframe(IRichLogger logger, IFont2DCollection fonts, IInputManager input)
        {
            _logger = logger;
            _fonts = fonts;

            _font = _fonts.Medium;
            _input = input;
        }

        public void Queue(DialogueChain dialogue)
        {
            for (int i = 0; i < dialogue.Entries.Length; i++)
                Queue(dialogue.Entries[i]);
        }

        public void Queue(DialogueEntry dialogue)
        {
            _dialogueQueue.Enqueue(dialogue);
            _logger.Log("dialogue queued with text: " + dialogue.Text);
        }

        public void Interrupt(DialogueChain chain)
        {
            if (chain.Entries.Length == 0) return;

            string? previousName = _currentDialogue?.Name;

            _dialogueQueue.Clear();
            _currentDialogue = null;

            foreach (DialogueEntry entry in chain.Entries)
                _dialogueQueue.Enqueue(entry);

            if (previousName is not null && previousName != chain.Entries[0].Name)
                _providerTextSizeTweener = null;

            Next();
        }

        public void Next()
        {
            _isShowingDialogue = true; // so the property is immidiatelly true

            if (_dialogueQueue.Count == 0) throw new Exception();

            _logger.Log(">attempting dequeuing of dialogue with text: " + _dialogueQueue.Peek().Text);
            bool providerDiffers = _currentDialogue is not null && _currentDialogue.Name != _dialogueQueue.Peek().Name;
            if (providerDiffers) _logger.Log("dialogue has new provider of name: " + _dialogueQueue.Peek().Name);

            _currentDialogue = _dialogueQueue.Dequeue();
            _currentDialogueDrawArgs = DialogueDrawArgs.FromInfo(_currentDialogue);

            _toDrawDialogueText = string.Empty;
            _msSinceLastChar = 0;
            _charsRead = 0;
            _postTimeRead = 0;

            _dialogueDismissed = false;
            _isAwaitingMouseDialogueHover = true;
            if (providerDiffers || _providerTextSizeTweener == null) // initialize or refresh.
            {
                _providerTextSizeTweener = new Tweener<float>(0.0001f, 1f, 1, Ease.Sine.Out); // 0 does not work with size calculations..
                _providerTextSizeTweener.Start();
            }

            _logger.Success();
        }

        public void Update(int elapsedMilliseconds)
        {
            _isShowingDialogue = false; // can get overriden this update call

            _msSinceLastChar += elapsedMilliseconds;

            if (_dialogueQueue.Count > 0 && (_currentDialogue is null || _dialogueDismissed))
                Next();

            if (_currentDialogue is not null) // dialogue is here!
            {
                if (!_dialogueDismissed)
                {
                    if (_toDrawDialogueText == _currentDialogue.Text) // if no text is left to add
                    {
                        _postTimeRead += elapsedMilliseconds; // only add postread if text is full
                        if (_dialogueQueue.Count > 0 && _postTimeRead > Textframe.PostEntryMs)
                        {
                            Next(); // ..and queue is full, go next.
                        }
                        else if (_dialogueQueue.Count == 0 && _postTimeRead > PostDialogueMs)
                        {
                            // All dialogue has finished; auto-dismiss the frame, but keep the
                            // entry around so hovering the hitbox can bring it back up.
                            _dialogueDismissed = true;
                            _isAwaitingMouseDialogueHover = false;
                        }
                    }
                    else if (_msSinceLastChar > _currentDialogueDrawArgs!.Value.MSPerCharacterMap[_charsRead]) // else if its time for a new char..
                    {
                        _toDrawDialogueText += _currentDialogue.Text[_charsRead]; // ..add said char.
                        _charsRead++;
                        _msSinceLastChar = 0;
                    }
                }

                _providerTextSizeTweener!.Update(elapsedMilliseconds / 1000f);
                _providerTextScaleCoefficient = MathF.Min(_providerTextSizeTweener.Value, _dialogueShowCoefficient > 0.9f ? 1f : _dialogueShowCoefficient);

                _dialogueTextPos = _bounds.Location + new Point((int)(_bounds.Width / 2f - _font.FastMeasure(_toDrawDialogueText).X / 2f), (int)(_bounds.Height / 2f));
                _providerTextPos = _bounds.Location + new Point((int)(_bounds.Width / 2f - _font.FastMeasure(_currentDialogue.Name).X * _providerTextScaleCoefficient / 2f), (int)(BoxHeight - _font.Dimensions.Y - 5));

                if (_isAwaitingMouseDialogueHover) _isShowingDialogue = true;
                if (_hitbox.Contains(_input.Mouse.Position) && !_hide)
                {
                    _isAwaitingMouseDialogueHover = false;
                    _isShowingDialogue = true;
                }
                else if (!_isAwaitingMouseDialogueHover)
                {
                    _isShowingDialogue = false;
                }
            }

            NumberHelper.Approach(ref _dialogueShowCoefficient, _isShowingDialogue ? 1f : 0f, elapsedMilliseconds);

            _bounds = new Rectangle(
                (int)Centering.CenterX(BoxWidth, 0, STOLON.VWidth).X,
                (int)((BoxHeight * _dialogueShowCoefficient - BoxHeight) + BoxOffsetY) - (_hide ? 100 : 0),
                BoxWidth, BoxHeight
            );

            _hitbox = new Rectangle(_bounds.X, 0, _bounds.Width, _bounds.Height + _bounds.Y);
        }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.DrawArea(_bounds, Color.Black);
            if (_currentDialogue is not null)
            {
                drawingContext.DrawString(_font, _toDrawDialogueText, _dialogueTextPos.ToVector2());
                drawingContext.DrawString(_font, _currentDialogue.Name.ToUpper(), _providerTextPos.ToVector2(), _providerTextScaleCoefficient);
            }
            drawingContext.DrawRectangle(_bounds, Color.White, Interface.LineWidth);
        }
    }
}