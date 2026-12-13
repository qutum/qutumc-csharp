//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// lexical parser
public interface Lexer<L> : IDisposable
{
	bool Next();
	// current lex location, -1 before first Next()
	X<L> Loc();
	L Lex();
	L Lex(X<L> loc);

	Span<L> Lexs(Jot<X<L>> j, Span<L> s);
	IEnumerable<L> Lexs(Jot<X<L>> j);
}

public class LerStr(string read) : Lexer<char>
{
	protected string read = read;
	protected X<char> loc = X<char>._l;

	void IDisposable.Dispose() { read = null; loc = X<char>._l; }

	public bool Next() => loc.IncLess(new(read.Length));
	public X<char> Loc() => loc;
	public char Lex() => read[+loc];
	public char Lex(X<char> loc) => read[+loc];

	public Span<char> Lexs(Jot<X<char>> j, Span<char> s) { read.AsSpan(j.range).CopyTo(s); return s; }
	public string Lexs(Jot<X<char>> j) => read[j.range];
	IEnumerable<char> Lexer<char>.Lexs(Jot<X<char>> j) => Lexs(j);
}

public class LerByte(byte[] read) : Lexer<byte>
{
	protected byte[] read = read;
	protected Bytex loc = Bytex._l;

	void IDisposable.Dispose() { read = null; loc = Bytex._l; }

	public bool Next() => loc.IncLess(new(read.Length));
	public Bytex Loc() => loc;
	public byte Lex() => read[+loc];
	public byte Lex(Bytex loc) => read[+loc];

	public Span<byte> Lexs(BytexJ j, Span<byte> s) { read.AsSpan(j.range).CopyTo(s); return s; }
	public IEnumerable<byte> Lexs(BytexJ j) => new Arr<Bytex, byte, X0>(read, j);
}

public abstract class LerArr<L, Ls> : Lexer<L> where Ls : IArrAd<X<L>, L, X0>, new()
{
	protected X<L> loc; // lexs size, current loc
	protected Ls lexs;

	public virtual void Dispose() { loc = X<L>._l; lexs = []; }
	protected void Add(L lex) => lexs = (Ls)lexs.Ad(lex);

	public abstract bool Next();
	public X<L> Loc() => loc;
	public L Lex() => lexs[loc];
	public L Lex(X<L> loc) => lexs[loc];

	public Span<L> Lexs(Jot<X<L>> j, Span<L> s) { lexs.Jot(j).CopyTo(s); return s; }
	public IEnumerable<L> Lexs(Jot<X<L>> j) => lexs.Jot(j);
}

public class LerLine<L, J> : Lexer<L> where L : struct, INumberBase<L> where J : IJot<X<L>>
{
	Lexer<L> read;
	List0<X<J>, J> jots;
	List1<int, J> errs;
	Arr<int, X<L>, X0> lines = []; // { 0, read.loc after first eol ... }

	public IDisposable Begin(Lexer<L> read, List0<X<J>, J> jots, List1<int, J> errs)
	{
		Dispose();
		this.read = read; this.jots = jots; this.errs = errs;
		return this;
	}
	public virtual void Dispose() { lines.Clear(); lines.Ad(X<L>.Z); }

	public bool Next()
	{
		var ok = read.Next();
		if (ok && int.CreateTruncating(read.Lex()) == '\n')
			lines.Ad(read.Loc() + 1);
		return ok;
	}
	public X<L> Loc() => read.Loc();
	public L Lex() => read.Lex();
	public L Lex(X<L> loc) => read.Lex(loc);

	public Span<L> Lexs(Jot<X<L>> j, Span<L> s) => read.Lexs(j, s);
	public IEnumerable<L> Lexs(Jot<X<L>> j) => read.Lexs(j);

	// first line and column are 1, column is X<L> inside line
	public (int line, X<L> col) LineCol(X<L> readLoc)
	{
		if (lines.BinFind(readLoc, out var line))
			line++;
		return (line, readLoc - lines[line - 1] + 1);
	}
	public (int line, X<L> col) LineCol(X<J> j) => LineCol(jots[j].on);

	// first line and column are 1, column is X<L> inside line, error: ~err index
	public (Jot line, Jot<X<L>> col) LineCol(Jot<X<J>> j)
	{
		X<L> xo, xv;
		if (j.on >= 0) {
			var (on, _, via) = j;
			if (jots.nil) return default;
			xo = on < jots.via ? jots[on].on : jots[on - 1].via;
			xv = on < via ? jots[via - 1].via.Max(xo) : xo;
		}
		else {
			var (on, _, via) = (Jot)j;
			on = ~on; via = ~via;
			xo = on < errs.via ? errs[on].on : errs[on - 1].via;
			xv = on < via ? errs[via - 1].via.Max(xo) : xo;
		}
		var (lo, co) = LineCol(xo); var (lt, cv) = LineCol(xv);
		return ((lo, lt, ..), (co, cv));
	}
}
