//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
global using qutum.parser;
global using System;
global using System.Collections;
global using System.Collections.Generic;
global using System.Diagnostics;
global using System.IO;
global using System.Linq;
global using System.Numerics;
global using System.Runtime.InteropServices;
global using System.Text;
//
// wad index
global using Wadx = qutum.parser.X<qutum.parser.XWad>;
// alt index
global using Altx = qutum.parser.X<qutum.parser.XAlt>;
// alt indexes
global using AltxS = qutum.parser.BitSet<qutum.parser.X<qutum.parser.XAlt>>;
global using Bytex = qutum.parser.X<byte>;
global using BytexJ = qutum.parser.Jot<qutum.parser.X<byte>>;
// alt.con index
global using Conx = qutum.parser.X<qutum.parser.XAltCon>;
// SynForm index
global using Formx = qutum.parser.X<qutum.parser.SerForm>;
global using Itemx = qutum.parser.X<qutum.parser.XItem>;
global using Jot = qutum.parser.Jot<int>;
// key ordinal type
global using Kord = char;
// key ordinal index
global using Kordx = qutum.parser.X<char>;
// key ordinal indexes
global using KordxS = qutum.parser.BitSet<qutum.parser.X<char>>;
// recovery key ordinal index
global using Krecx = qutum.parser.X<sbyte>;
// name ordinal type
global using Nord = ushort;
// name ordinal index
global using Nordx = qutum.parser.X<ushort>;
// stack index
global using Stax = qutum.parser.X<qutum.parser.Stack<char, qutum.parser.SyntStr>>;
// unit index
global using Unitx = qutum.parser.X<qutum.parser.XUnit>;

namespace qutum.parser;

public struct XWad { }
public struct XAlt { }
public struct XAltCon { }
public struct XUnit { }
struct XItem { }

public enum WadOk : int
{
	errByte = 0,
	errEor = -1,
	ok = -2,
	eor = -3,
}

internal enum UnitHow : int
{
	match = -1, mismatch = -3,
}

/// <summary>make synt for alt</summary>
public enum AltSynt : sbyte
{
	/// <summary>same as <see cref="Synter{K, L, N, T, Ler}.synt"/></summary>
	ser = 0,
	/// <summary>do not make synt</summary>
	omit = -1,
	/// <summary>make synt</summary>
	make = 1,
	/// <summary>lift left synt</summary>
	left = 2,
	/// <summary>lift right synt</summary>
	right = 3,
}

/// <summary>how to treat clash</summary>
public enum AltClash : int
{
	reject = -1,
	left = -2,
	right = -3,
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
	public static readonly string[] BYTE; // {each byte: byte as char as string}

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
		{ for (var x = 0; x < set.Length; x++) yield return set.Span[x]; }
		public override readonly string ToString() => new(set.Span);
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
