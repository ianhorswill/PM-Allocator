using System.Text;

namespace PM_Allocator.Allocator
{
    public class TermParser(TextReader stream)
    {
        private char Next => (char)stream.Peek();
        private char Get() => AtEnd?throw new Exception("Premature end of term"):(char)stream.Read();

        private bool AtEnd => stream.Peek() < 0;

        private static bool IsIdentifierChar(char c) => c == '_' || char.IsAsciiLetterOrDigit(c);

        public TermParser(string s) : this(new StringReader(s))
        { }

        public IEnumerable<Term> Parse()
        {
            while (!AtEnd)
                yield return GetTerm();
        }

        public static IEnumerable<Term> Parse(string s) => new TermParser(s).Parse();

        private void SwallowWhitespace()
        {
            while (!AtEnd && char.IsWhiteSpace(Next)) stream.Read();
        }

        private StringBuilder tokenBuffer = new();

        private string? GetToken(Predicate<char> accept)
        {
            tokenBuffer.Clear();
            SwallowWhitespace();
            while (!AtEnd && accept(Next)) tokenBuffer.Append(Get());
            SwallowWhitespace();
            if (tokenBuffer.Length == 0)
                return null;
            return tokenBuffer.ToString();
        }

        private string? GetFunctor() => GetToken(IsIdentifierChar);

        private string GetArgument()
        {
            SwallowWhitespace();
            if (Next != '"') return GetToken(IsIdentifierChar)!;
            Get(); // Swallow quote
            var t = GetToken(c => c != '"')!;
            Get(); // Swallow quote
            return t;
        }

        private List<string> arglistBuffer = new();
        private Term GetTerm()
        {
            SwallowWhitespace();
            // Read functor
            var f = GetFunctor() ?? throw new Exception($"Malformed term; missing functor name; found {Next} instead.");

            // Read arglist
            if (Next != '(')
                throw new Exception($"Malformed term in output.  Expected '(' after {f} but got '{Next}'");
            Get();  // Swallow paren

            arglistBuffer.Clear();
            SwallowWhitespace();
            while (!AtEnd && Next != ')')
            {
                arglistBuffer.Add(GetArgument()??throw new Exception($"Malformed term; found empty or malformed argument in term with functor {f}."));
                SwallowWhitespace();
                if (Next == ',') Get();
            }

            if (AtEnd)
                throw new Exception($"Premature end of term with functor {f}; missing close paren.");
            if (Next != ')')
                throw new Exception($"Malformed term in output.  Expected ')' at end of arglist for {f} but got '{Next}'");
            Get();  // Swallow paren
            SwallowWhitespace();
            return new Term(f, arglistBuffer.ToArray());
        }
    }
}
