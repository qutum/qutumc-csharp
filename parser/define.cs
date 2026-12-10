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
// alt index
global using Altx = qutum.parser.X<qutum.parser.XAlt>;
// alt indices
global using AltXs = qutum.parser.BitSet<qutum.parser.X<qutum.parser.XAlt>>;
global using Bytex = qutum.parser.X<byte>;
// alt.con index
global using Conx = qutum.parser.X<qutum.parser.XAltCon>;
// SynForm index
global using Formx = qutum.parser.X<qutum.parser.SerForm>;
global using Itemx = qutum.parser.X<qutum.parser.XItem>;
global using Jot = qutum.parser.Jot<int>;
global using JotBx = qutum.parser.Jot<qutum.parser.X<byte>>;
// key ordinal type
global using Kord = char;
// key ordinal index
global using Kordx = qutum.parser.X<char>;
// key ordinal indices
global using KordXs = qutum.parser.BitSet<qutum.parser.X<char>>;
// recovery key ordinal index
global using Krecx = qutum.parser.X<sbyte>;
// name ordinal type
global using Nord = ushort;
// name ordinal index
global using Nordx = qutum.parser.X<ushort>;
// stack index
global using Stax = qutum.parser.X<qutum.parser.Stack<char, qutum.parser.SyntStr>>;

namespace qutum.parser;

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
