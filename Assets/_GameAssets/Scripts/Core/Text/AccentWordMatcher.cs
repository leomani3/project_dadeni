using System;
using System.Collections.Generic;
using System.Linq;

namespace Deckbuilder.Text
{
    public readonly struct AccentWordMatch
    {
        public readonly int Start;
        public readonly int Length;
        public readonly int WordIndex;
        public readonly bool HasExplicitColor;
        public readonly bool IsIconOnly;

        public AccentWordMatch(int _start, int _length, int _wordIndex, bool _hasExplicitColor, bool _isIconOnly = false)
        {
            Start = _start;
            Length = _length;
            WordIndex = _wordIndex;
            HasExplicitColor = _hasExplicitColor;
            IsIconOnly = _isIconOnly;
        }
    }

    public class AccentWordMatcher
    {
        public const int CARD_NAME_INDEX = -1;

        private const string CARD_NAME_OPENING_TAG = "<card>";
        private const string CARD_NAME_CLOSING_TAG = "</card>";
        private const string ICON_OPENING_TAG = "<icon>";
        private const string ICON_CLOSING_TAG = "</icon>";
        private const string NO_PARSE_OPENING_TAG = "<noparse>";
        private const string NO_PARSE_CLOSING_TAG = "</noparse>";

        private static readonly char[] TagDelimiters = { '<', '>' };

        private readonly struct Spelling
        {
            public readonly string Text;
            public readonly int WordIndex;

            public Spelling(string _text, int _wordIndex)
            {
                Text = _text;
                WordIndex = _wordIndex;
            }
        }

        private readonly Dictionary<char, List<Spelling>> m_spellingsByFirstLetter = new Dictionary<char, List<Spelling>>();

        public AccentWordMatcher(IReadOnlyList<IReadOnlyList<string>> _spellingsPerWord)
        {
            for (int _wordIndex = 0; _wordIndex < _spellingsPerWord.Count; _wordIndex++)
            {
                foreach (string _spelling in _spellingsPerWord[_wordIndex])
                {
                    if (!string.IsNullOrWhiteSpace(_spelling))
                        AddSpelling(_spelling.Trim(), _wordIndex);
                }
            }

            foreach (List<Spelling> _spellings in m_spellingsByFirstLetter.Values)
                _spellings.Sort((_a, _b) => _b.Text.Length.CompareTo(_a.Text.Length));
        }

        public static string TagCardName(string _name)
        {
            return CARD_NAME_OPENING_TAG + _name + CARD_NAME_CLOSING_TAG;
        }

        public static string TagIcons(string _word, int _count)
        {
            return string.Join(" ", Enumerable.Repeat(ICON_OPENING_TAG + _word + ICON_CLOSING_TAG, _count));
        }

        public static string GetMatchedText(string _text, AccentWordMatch _match)
        {
            if (_match.IsIconOnly)
                return _text.Substring(_match.Start + ICON_OPENING_TAG.Length, _match.Length - ICON_OPENING_TAG.Length - ICON_CLOSING_TAG.Length);

            if (_match.WordIndex != CARD_NAME_INDEX)
                return _text.Substring(_match.Start, _match.Length);

            int _nameLength = _match.Length - CARD_NAME_OPENING_TAG.Length - CARD_NAME_CLOSING_TAG.Length;
            return _text.Substring(_match.Start + CARD_NAME_OPENING_TAG.Length, _nameLength);
        }

        public void FindMatches(string _text, List<AccentWordMatch> _matches)
        {
            _matches.Clear();

            int _colorDepth = 0;
            int _position = 0;

            while (_position < _text.Length)
            {
                if (TryReadTag(_text, _position, out int _tagLength))
                {
                    if (StartsWith(_text, _position, NO_PARSE_OPENING_TAG))
                    {
                        int _end = _text.IndexOf(NO_PARSE_CLOSING_TAG, _position, StringComparison.OrdinalIgnoreCase);
                        _position = _end < 0 ? _text.Length : _end + NO_PARSE_CLOSING_TAG.Length;
                        continue;
                    }

                    if (StartsWith(_text, _position, CARD_NAME_OPENING_TAG))
                    {
                        int _closingTag = _text.IndexOf(CARD_NAME_CLOSING_TAG, _position, StringComparison.OrdinalIgnoreCase);

                        if (_closingTag >= 0)
                        {
                            int _length = _closingTag + CARD_NAME_CLOSING_TAG.Length - _position;
                            _matches.Add(new AccentWordMatch(_position, _length, CARD_NAME_INDEX, _colorDepth > 0));
                            _position += _length;
                            continue;
                        }
                    }

                    if (StartsWith(_text, _position, ICON_OPENING_TAG)
                        && TryMatchAt(_text, _position + _tagLength, out Spelling _iconSpelling)
                        && StartsWith(_text, _position + _tagLength + _iconSpelling.Text.Length, ICON_CLOSING_TAG))
                    {
                        int _length = _tagLength + _iconSpelling.Text.Length + ICON_CLOSING_TAG.Length;
                        _matches.Add(new AccentWordMatch(_position, _length, _iconSpelling.WordIndex, _colorDepth > 0, true));
                        _position += _length;
                        continue;
                    }

                    if (StartsWith(_text, _position, "<color=") || StartsWith(_text, _position, "<#"))
                        _colorDepth++;
                    else if (StartsWith(_text, _position, "</color>"))
                        _colorDepth = Math.Max(0, _colorDepth - 1);

                    _position += _tagLength;
                    continue;
                }

                if (TryMatchAt(_text, _position, out Spelling _spelling))
                {
                    _matches.Add(new AccentWordMatch(_position, _spelling.Text.Length, _spelling.WordIndex, _colorDepth > 0));
                    _position += _spelling.Text.Length;
                    continue;
                }

                _position++;
            }
        }

        private void AddSpelling(string _spelling, int _wordIndex)
        {
            char _key = char.ToLowerInvariant(_spelling[0]);

            if (!m_spellingsByFirstLetter.TryGetValue(_key, out List<Spelling> _spellings))
            {
                _spellings = new List<Spelling>();
                m_spellingsByFirstLetter.Add(_key, _spellings);
            }

            _spellings.Add(new Spelling(_spelling, _wordIndex));
        }

        private bool TryMatchAt(string _text, int _position, out Spelling _match)
        {
            _match = default;

            if (_position > 0 && IsWordCharacter(_text[_position - 1]))
                return false;

            if (_position >= _text.Length || !m_spellingsByFirstLetter.TryGetValue(char.ToLowerInvariant(_text[_position]), out List<Spelling> _spellings))
                return false;

            foreach (Spelling _spelling in _spellings)
            {
                int _end = _position + _spelling.Text.Length;

                if (_end < _text.Length && IsWordCharacter(_text[_end]))
                    continue;

                if (!StartsWith(_text, _position, _spelling.Text))
                    continue;

                _match = _spelling;
                return true;
            }

            return false;
        }

        private static bool IsWordCharacter(char _character)
        {
            return char.IsLetterOrDigit(_character) || _character == '_';
        }

        private static bool StartsWith(string _text, int _position, string _value)
        {
            return string.Compare(_text, _position, _value, 0, _value.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static bool TryReadTag(string _text, int _position, out int _length)
        {
            _length = 0;

            if (_text[_position] != '<' || _position + 1 >= _text.Length)
                return false;

            char _first = _text[_position + 1];

            if (!char.IsLetter(_first) && _first != '/' && _first != '#')
                return false;

            int _end = _text.IndexOfAny(TagDelimiters, _position + 1);

            if (_end < 0 || _text[_end] != '>')
                return false;

            _length = _end - _position + 1;
            return true;
        }
    }
}
