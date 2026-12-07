//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
global using Bytex = qutum.parser.X<byte>;
global using JotBx = qutum.parser.Jot<qutum.parser.X<byte>>;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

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
	protected X<char> loc = X<char>.No;

	void IDisposable.Dispose() { read = null; loc = X<char>.No; }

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
	protected Bytex loc = Bytex.No;

	void IDisposable.Dispose() { read = null; loc = Bytex.No; }

	public bool Next() => loc.IncLess(new(read.Length));
	public Bytex Loc() => loc;
	public byte Lex() => read[+loc];
	public byte Lex(Bytex loc) => read[+loc];

	public Span<byte> Lexs(JotBx j, Span<byte> s) { read.AsSpan(j.range).CopyTo(s); return s; }
	public IEnumerable<byte> Lexs(JotBx j) => new Arr<Bytex, byte, X0>(read, j);
}

public abstract class LerArr<L, Ls> : Lexer<L> where Ls : IArr<X<L>, L, X0>, new()
{
	protected X<L> loc; // lexs size, current loc
	protected Ls lexs;

	public virtual void Dispose() { loc = X<L>.No; lexs = []; }
	protected void Add(L lex) => lexs = (Ls)lexs._Add(lex);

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
	List<X<J>, J> jots;
	List1<int, J> errs;
	Arr<int, X<L>, X0> lines = []; // { 0, read.loc after first eol ... }

	public IDisposable Begin(Lexer<L> read, List<X<J>, J> jots, List1<int, J> errs)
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
		var line = lines.BinFind(readLoc, false);
		line = (line ^ line >> 31) + (~line >>> 31);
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

public static class ByteSet
{
	public static readonly bool[] L = new bool[129],// single line, no \r \n, \x80
								LL = new bool[129], // multi lines
								D = new bool[129],  // decimal
								X = new bool[129],  // hexadecimal
								A = new bool[129],  // alphabet
								W = new bool[129],  // word, decimal or alphabet or _
								O = new bool[129];  // operator
	public static readonly string ALL, LINE, LINES, DEC, HEX, ALPHA, WORD, OP;
	public static readonly string[] BYTE; // [each byte]

	public static readonly One All, Line, Lines, Dec, Hex, Alpha, Word, Op;

	static ByteSet()
	{
		for (char t = '\0'; t < 127; t++) {
			L[t] = t is >= ' ' or '\t';
			LL[t] = t is >= ' ' or '\t' or '\n' or '\r';
			D[t] = t is >= '0' and <= '9';
			X[t] = D[t] || t is >= 'a' and <= 'f' or >= 'A' and <= 'F';
			A[t] = t is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
			W[t] = D[t] || A[t] || t == '_';
		}
		L[128] = LL[128] = true;
		foreach (var t in "!\"#$%&'()*+,-./:;<=>?@[\\]^`{|}~")
			O[t] = true;
		var all = Enumerable.Range(0, 129).Select(b => (char)b);
		ALL = new string([.. all]);
		LINE = new string([.. all.Where(b => L[b])]);
		LINES = new string([.. all.Where(b => LL[b])]);
		DEC = new string([.. all.Where(b => D[b])]);
		HEX = new string([.. all.Where(b => X[b])]);
		ALPHA = new string([.. all.Where(b => A[b])]);
		WORD = new string([.. all.Where(b => W[b])]);
		OP = new string([.. all.Where(b => O[b])]);
		BYTE = [.. all.Select(b => new string(b, 1))];
		(All, Line, Lines, Dec, Hex, Alpha, Word, Op) = (ALL, LINE, LINES, DEC, HEX, ALPHA, WORD, OP);
	}

	public struct One : IEnum<char>
	{
		ReadOnlyMemory<char> set;

		public static implicit operator One(ReadOnlyMemory<char> s) => new() { set = s };
		public static implicit operator One(Memory<char> s) => new() { set = s };
		public static implicit operator One(string s) => s.AsMemory();
		public static One operator +(One o, One include) => o.Union(include).ToArray().AsMemory();
		public static One operator -(One o, One exclude) => o.Except(exclude).ToArray().AsMemory();

		public readonly int size => set.Length;
		public readonly ReadOnlySpan<char> Span => set.Span;
		public readonly IEnumerator<char> GetEnumerator()
		{
			for (var x = 0; x < set.Length; x++) yield return set.Span[x];
		}
	}

	public static string Esc<K>(K k)
	{
		if (k is byte bb && bb >= 128)
			return "\\U";
		if (k is char c || k is byte b && (c = (char)b) == c)
			return c is > ' ' and < (char)127 ? c.ToString()
				: c == ' ' ? "\\s" : c == '\t' ? "\\t" : c == '\n' ? "\\n" : c == '\r' ? "\\r"
				: c >= 128 ? $"\\U{c:x04}" : c == 0 ? "\\0" : $"\\x{c:x02}";
		return k.ToString();
	}
}
