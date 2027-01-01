//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
global using qutum.baser;
global using qutum.parser;
global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Text;
//
global using Wadx = qutum.baser.X<qutum.parser.XWad>;
global using Bytex = qutum.baser.X<byte>;
global using BytexJ = qutum.baser.Jot<qutum.baser.X<byte>>;
global using K = qutum.syntax.Lek;
global using Kord = char;
global using Lexi = qutum.parser.Lexi<qutum.syntax.Lek>;
global using Lexix = qutum.baser.X<qutum.parser.Lexi<qutum.syntax.Lek>>;
global using N = qutum.syntax.Syn;
global using Nord = ushort;

namespace qutum.syntax;

using B = ByteSet;
using One = ByteSet.One;

public static partial class Util
{
	extension(K key)
	{
		public bool IsGroup() => (byte)key == 0;
		public bool IsKind() => (ushort)key is > 0 and < 16;
		public bool IsSingle() => (ushort)key is >= 16 and <= 255;
		public bool InGroup(K aim) => (int)(key & aim) != 0;
		public bool InGroupAll(K aim) => (int)(key & aim) == (int)aim;
		public byte InKind() => (byte)((ushort)key >> 8);
		public bool InKind(K aim) => (byte)((int)key >> ((int)key >> 24)) == (byte)aim;
		public bool In(K aim) =>
			aim.IsGroup() ? key.InGroup(aim) : aim.IsKind() ? key.InKind(aim) : key == aim;
		/// <summary>key ordinal byte for single or which kind</summary>
		public Kord Ordin() => (Kord)(byte)((int)key >> ((int)key >> 24));
	}
}

// lexemes
public enum Lek : int
{
	// 0 for end of read
	// kinds, 255<<8
	LIT = 1, // literals
	BIN1,
	BIN2,
	BIN3,  // logical binary operators
	BIN4,  // comparison binary operators
	BIN53, // arithmetic binary operators
	BIN57, // arithmetic binary operators
	BIN67, // bitwise binary operators
	BIN7,
	PRE,   // prefix operators
	POST,  // postfix operators
	POSTD, // dense postfix operators

	// singles
	QUO = 16,
	// singles in proem, phrase, binary groups
	INP = Bin | QUO + 1 & 255, ORB, XORB,
	LP = Proem | XORB + 1 & 255, LCB, LSB = Junct | LCB + 1,
	RP = Phr | LSB + 1 & 255, RCB, RSB,
	// singles of blank group
	EOL = Blank | RSB + 1 & 255, IND, INDR, DED, DEDR, INDJ,
	SP, COM, COMB, PATH, DEC, HEX,

	// inside one kind
	// literal
	STR = Phr | Kind | LIT << 8 | 1, STRB, NAME, INT, FLOAT,
	// logical
	OR = Bin | Kind | BIN3 << 8 | 1, XOR, AND,
	// comparison
	EQ = Bin | Kind | BIN4 << 8 | 1, UEQ, LEQ, GEQ, LT, GT,
	// arithmetic
	ADD = Bin | Kind | BIN53 << 8 | 1, SUB,
	MUL = Bin | Kind | BIN57 << 8 | 1, DIV, MOD, DIVF, MODF,
	// bitwise
	SHL = Bin | Kind | BIN67 << 8 | 1, SHR, ANDB,
	// prefix: logical, arithmetic, bitwise
	NOT = Proem | Kind | PRE << 8 | 1, POSI, NEGA, NOTB,
	// postfix
	RUN = Phr | Junct | Kind | POST << 8 | 1,
	// dense postfix
	RUND = POSTD << 8 | POST << 8 ^ RUN,

	// multi groups, 255<<16
	Proem  /**/= 0x_01_0000, // proem
	Phr    /**/= 0x_02_0000, // phrase
	Junct  /**/= 0x_04_0000, // junct
	Bin    /**/= 0x_08_0000 | Junct, // binary, also junct
	Blank  /**/= 0x_80_0000, // blank
	Kind   /**/= 0x800_0000, // inside one kind, 8<<24
}

// lexic parser
public partial class Lexier
{
	static LexGram<K> Grammar => new LexGram<K>()
	.k(K.INP).w[","].k(K.QUO).w["="]

	.k(K.OR).w["|"].k(K.XOR).w["!="].k(K.AND).w["&"].k(K.NOT).w["!"]

	.k(K.EQ).w["=="].k(K.UEQ).w["/="]
	.k(K.LEQ).w["<="].k(K.GEQ).w[">="].k(K.LT).w["<"].k(K.GT).w[">"]

	.k(K.ADD).w["+"].k(K.SUB).w["-"]
	.k(K.MUL).w["*"].k(K.DIV).w["/"].k(K.MOD).w["%"]
	.k(K.DIVF).w["//"].k(K.MODF).w["%%"]

	.k(K.ORB).w["||"].k(K.XORB).w["++"].k(K.ANDB).w["&&"].k(K.NOTB).w["--"]
	.k(K.SHL).w["<<"].k(K.SHR).w[">>"]

	.k(K.LP).w["("].k(K.LSB).w["["].k(K.LCB).w["{"]
	.k(K.RP).w[")"].k(K.RSB).w["]"].k(K.RCB).w["}"]

	.k(K.EOL).w["\n"]["\r\n"]
	.k(K.SP).w[(One)" \t"] // [\s\t]  |+\s+|+\t+
			.w[[]][" ", ..].loop["\t", ..].loop

	.k(K.COM).w["##"] // ##  |[\A^\n]+
			.w[[]][B.All - "\n", ..]
	.k(K.COMB).w["\\", .., "#"] // \\+#  +#\\+|+#|+[\A^#]+
			.w["#", "\\", ..].loop["#"].loop[B.All - "#", ..].loop

	.k(K.STRB).w["\\", .., "\""] // \\+"  +"\\+|+"|+[\A^"]+
			.w["\"", "\\", ..].loop["\""].loop[B.All - "\"", ..].loop
	.k(K.STR).w["\""] // "  *"|\n|\r\n|+[\L^"\\]+|+\\[0tnr".`\\]|+\\x\x\x|+\\u\x\x\x\x
			.redo[(One)"\"\n"]["\r\n"]
				[B.Line - "\"\\", ..].loop
				["\\", (One)"0tnr\".`\\"].loop
				["\\x", B.Hex, B.Hex].loop["\\u", B.Hex, B.Hex, B.Hex, B.Hex].loop

	.k(K.PATH).w["`"][".`"] // .?`  *`|\n|\r\n|+.|+[\L^.`\\]+|+\\[0tnr".`\\]|+\\x\x\x|+\\u\x\x\x\x
			.redo[(One)"`\n"]["\r\n"]["."].loop
				[B.Line - ".`\\", ..].loop
				["\\", (One)"0tnr\".`\\"].loop
				["\\x", B.Hex, B.Hex].loop["\\u", B.Hex, B.Hex, B.Hex, B.Hex].loop

	.k(K.NAME).w[B.Alpha + "_"][B.Alpha + "_", B.Word, ..] // [\a_]\w*
	.k(K.RUN).w["."] // .|.[\a_]\w*
				[".", B.Alpha + "_"][".", B.Alpha + "_", B.Word, ..]

	.k(K.HEX).w["0x"]["0X"] // 0[xX]  _*\x+  |+_*\x+  |.\x+  |+_+\x+  |[pP][\+\-]?\d+|[xX][\+\-]?\x+
			.w[B.Hex]["_", .., B.Hex]
			.w[[]][B.Hex, ..].loop["_", .., B.Hex, ..].loop
			.w[[]][".", B.Hex, ..]
			.w[[]]["_", .., B.Hex, ..].loop
			.w[[]][(One)"pP", B.Dec, ..][(One)"pP", (One)"+-", B.Dec, ..]
				[(One)"xX", B.Hex, ..][(One)"xX", (One)"+-", B.Hex, ..]
	.k(K.DEC) // 0|[1-9]  |+_*\d+  |.\d+  |+_+\d+  |[eE][\+\-]?\d+  |[fF]
			.w["0"][B.Dec - "0"]
			.w[[]][B.Dec, ..].loop["_", .., B.Dec, ..].loop
			.w[[]][".", B.Dec, ..]
			.w[[]]["_", .., B.Dec, ..].loop
			.w[[]][(One)"eE", B.Dec, ..][(One)"eE", (One)"+-", B.Dec, ..]
			.w[[]][(One)"fF"]
	;
}

public enum Syn : Nord
{
	__ = default,
	qutum,
	// block serie
	Block, block, nook, jsqu,
	// inside block
	sen, with, nookr, nooks, Junc, junc, jbin, Jsqu, jpost,
	// expression
	exp, phr, inp, squ,
}

public class Synt : Synt<N, Synt, Lexi>
{
}

public partial class Synter
{
	static SynGram<K, N> Grammer => new SynGram<K, N>()
	.n(N.qutum)._[N.Block].synt
	.n(N.Block)._[N.block]._[[]]
	.n(N.block)._[N.sen, N.with, N.Block].syntRight.label("block")
	.n(N.nook).__[N.sen, N.with, N.nook].syntRight._[[]]
	.n(N.jsqu).__[N.Jsqu, N.with, N.Block].syntRight.asName(N.block)

	.n(N.sen, "sentence")._[N.exp, K.EOL].recover
	.n(N.with).__[N.nookr, N.nooks, N.Junc]
	.n(N.nookr)._[K.INDR, N.nook, K.DEDR].synt._[[]] // rightmost nooks
	.n(N.nooks)._[K.IND, N.nook, K.DED]._[[]]
	.n(N.Junc).__[N.junc, N.Junc]._[[]]

	.n(N.junc)
			[K.INDJ, N.jbin, .., K.EOL, N.block, K.DED].recover.synt.label("junction")
			[K.INDJ, K.LSB, .., N.jsqu, K.DED].synt
			[K.INDJ, N.jpost, K.EOL, N.Block, K.DED].synt
	.n(N.jbin).__.GroupEach(K.Bin)
	.n(N.Jsqu).__[N.exp, K.RSB, K.EOL].recover.label("bracket junction")
	.n(N.jpost)._[K.POST, ..].synt._[K.POST, .., N.jpost].syntRight

	.n(N.inp)
			[N.phr, K.INP].clash // trailing comma
			[N.phr, K.INP, .., N.exp].clash.syntLeft.label("serial input")
	.n(N.exp, "expression", false)
			[N.exp, K.BIN1, .., N.exp].clash.syntLeft.label("bin1 operator")
			[N.exp, K.BIN2, .., N.exp].clash.syntLeft.label("bin2 operator")
			[N.exp, K.BIN3, .., N.exp].clash.syntLeft.label("logical operator")
			[N.exp, K.BIN4, .., N.exp].clash.syntLeft.label("comparison operator")
			[N.exp, K.BIN53, .., N.exp].clash.syntLeft.label("arithmetic operator")
			[N.exp, K.BIN57, .., N.exp].clash.syntLeft.label("arithmetic operator")
			[N.exp, K.ORB, .., N.exp].clash.syntLeft.label("bitwise operator")
			[N.exp, K.XORB, .., N.exp].clash.syntLeft.label("bitwise operator")
			[N.exp, K.BIN67, .., N.exp].clash.syntLeft.label("bitwise operator")
			[N.exp, K.BIN7, .., N.exp].clash.syntLeft.label("bin7 operator")
			[K.PRE, .., N.exp].clash.synt.label("prefix operator")
			[N.phr].clash
	.n(N.phr) // phrase
			[N.exp, K.POST, ..].clash.syntLeft.label("postfix operator")
			[N.exp, N.squ].clash // postfix square
			[K.LIT, ..].clash.synt.label("literal")
			[N.inp].clash
	.n(N.inp)
			[N.exp, N.exp].clash.syntLeft // higher for left associative
	.n(N.phr)
			[N.phr, K.POSTD, ..].clash.syntLeft.label("high postfix operator")
			[K.LP, .., N.exp, K.RP].clash.recover.label("parenth") // main lex for recovery
			[N.squ].clash
	.n(N.squ)
			[K.LSB, .., N.exp, K.RSB].clash.recover.synt.label("square bracket") // main lex for recovery
	;
}

/*	EXC		!	NOT
	QUO		"	STR?
	NUM		#	COM (HASH)
	DOL		$
	PER		%	MOD
	AMP		&	AND
	APO		'	STR?
	LP		(	LP
	RP		)	RP
	AST		*	MUL
	PLUS	+	ADD,POSI
	COM		,	INP
	HYP		-	SUB,NEGA
	DOT		.	RUN
	SLA		/	DIV
	COL		:
	SCOL	;
	LT		<	LT
	EQ		=	quote
	GT		>	GT
	QUE		?
	AT		@
	LSB		[	LSB
	BSLA	\	byte block
	RSB		]	RSB
	HAT		^
	UND		_	NAME
	BAPO	`	PATH
	LCB		{	LCB
	VER		|	OR
	RCB		}	RCB
	TIL		~
*/
