//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.syntax;

// lexic parser
public sealed partial class Lexier : LerArr<Lexi<K>, List0<Lexix, Lexi<K>>>
{
	public const int IndMin = 2, IndrMin = 6;
	public List1<int, Lexi<K>> blanks; // [blank except single eol and indent], merged into lexis at err
	public readonly List1<int, Lexi<K>> errs; // { error lexi }: not null, error in lexs: null
	public bool dump = false;

	public Lexier() { G = new(Grammar); errs = G.errs; }

	// results keep available
	public override void Dispose()
	{
		G.bufz = new(dump ? 65536 : 8);
		G.blanks = blanks;
		base.Dispose(); G.Dispose();
	}
	public IDisposable Begin(Lexer<byte> read)
	{
		Dispose();
		this.read.Begin(read, lexs, errs);
		G.Begin(this.read); G.Next(); gloc = G.Loc();
		Add(K.IND, default, inds[indz = 0] = 0); // whole read is indent 0
		indl = lexs.via; loc = default;
		return this;
	}

	public readonly LerLine<byte, Lexi<K>> read = new();
	readonly LexierGet G;
	Lexix gloc;
	int indz; // inds size from 1
	int[] inds = new int[50]; // {0, indent column...}
	Lexix indl; // indent start lexi

	public override bool Next()
	{
		if (loc.IncLess(lexs.via)) return true;
		var via = lexs.via;
	Next:
		if (via < lexs.via || G.Get(ref gloc, out var ok) is var (k, j, v) && !ok)
			return loc < lexs.via;

		switch (k) {

		case default(K):
			Indent(0, (G.left.j.via, G.left.j.via)); // eor
			break;
		case K.IND:
			break;

		case K.EOL:
			if (Left.key is >= K.EOL and <= K.INDR)
				G.Blank(k, j, null); // no eol for empty line, so no empty indent block
			else
				Add(G.lex);
			break;

		case K.ADD:
		case K.SUB:
			if ((Left.j.via < j.on || Left.key.InGroup(K.Proem | K.Blank))
				&& j.via == G.right.j.on && !G.right.key.InGroup(K.Blank))
				// left not dense and right dense, binary as prefix
				k = k switch { K.ADD => K.POSI, K.SUB => K.NEGA, _ => throw new() };
			Lexi(k, j, v);
			break;

		default:
			Lexi(k, j, v);
			break;
		}
		goto Next;
	}

	void Lexi(K k, BytexJ j, object v)
	{
		// indent at start of line
		if (G.left.key == K.EOL)
			Indent(0, (j.on, j.on));
		else if (G.left.key == K.IND)
			Indent((int)G.left.value, G.left.j);

		// left dense
		if (Left.j.via == j.on)
			if (k.InKind(K.POST) && Left.key.InGroup(K.Phr)) // postfix densely follows phrase, higher precedence
				k = (K)((int)k ^ (int)K.POST << 8 | (int)K.POSTD << 8);
			else if (k.InKind(K.LIT) && Left.key.InKind(K.LIT))
				G.Error(k, j, "literal can not densely follow literal");
			else if (k.InKind(K.PRE) && !Left.key.InGroup(K.Proem | K.Blank))
				G.Error(k, j, "prefix operator can densely follow proem or blank only");

		// junct at start of line
		if (G.left.key is K.EOL or K.IND && k.InGroup(K.Junct)) {
			Indent((G.left.key == K.IND ? (int)G.left.value : 0) + 3, (j.on, j.on), true); // between 2 and 4 column
			do
				Add(k, j, v);
			while (G.right.key.InKind(K.POST) // multi post as junct
				&& ((k, j, v) = G.Get(ref gloc, out var _)) is var _);
			if (!k.InGroup(K.Proem))
				Add(K.EOL, (j.via, j.via), null);
			indl = lexs.via; // junct indent start lexi
		}
		else
			Add(k, j, v);
	}
	void Add(K k, BytexJ j, object v) => Add(new() { key = k, j = j, value = v });

	// indent column from 0
	void Indent(int ind, BytexJ j, bool junct = false)
	{
		var i = Array.BinarySearch(inds, 1, indz, ind + IndMin); // indent with offset
		i ^= i >> 31; // >= 1
		var c = ind - inds[i - 1];
		// for i <= indz, drop these indents
		for (var x = indz; i <= x; indz = --x)
			if (x > i || c < IndrMin)
				Add(inds[x] - inds[x - 1] < IndrMin ? K.DED : K.DEDR,
					(j.on, j.on), inds[x]);
			else { // indent-right remains
				G.Error(K.INDR, j, "indent-right expected same as upper lines");
				inds[i] = ind;
				return;
			}
		// add indent
		if (c >= IndMin) {
			if (indl == lexs.via) // indent at start lexi, insert eol
				Add(K.EOL, (j.on, j.on), null);
			Add(c < IndrMin ? junct ? K.INDJ : K.IND : K.INDR, j, ind);
			indz = i;
			if (indz >= inds.Length) Array.Resize(ref inds, inds.Length << 1);
			inds[i] = ind;
			indl = lexs.via;
		}
	}

	Lexi<K> Left => lexs.tail;

	public static Kord Ordin(Lexier ler) => ler.lexs[ler.loc].key.Ordin();
}

// lexic parser base
internal sealed class LexierGet : Lexier<K, Buf<Lexix, Lexi<K>, X0>>
{
	internal Lexix bufz;
	internal List1<int, Lexi<K>> blanks; // [blank except single eol and indent], merged into lexis at err

	public LexierGet(LexGram<K> gram) : base(new LerMaker<K>(gram).Make()) { }

	public override void Dispose()
	{
		base.Dispose();
		lexs = new(bufz); Add(new() { key = K.EOL }); // eol at start of read, here size == 1
		loc = Lexix.Z;
		bs.Clear(); crlf = false; indent = 0; path.Clear();
	}

	public Lexi<K> left, lex, right;
	public (K k, BytexJ j, object v) Get(ref Lexix l, out bool ok)
	{
		ok = Next() || l < loc;
		if (!ok)
			return default;
		left = lexs[l - 1]; lex = lexs[l]; right = ++l < lexs.via ? lexs[l] : default;
		return (lex.key, lex.j, lex.value);
	}

	public new void Error(K k, BytexJ j, object value) => base.Error(k, j, value);
	public void Blank(K k, BytexJ j, object value) => blanks?.Ad(
		new() { key = k, j = j, value = value, err = 1 });

	protected override void WadErr(K k, Wadx wad, bool end, int Byte, BytexJ j)
	{
		if (k == K.PATH)
			k = K.NAME; // TODO
		base.WadErr(k, wad, end, Byte, j);
	}
	protected override void Eor(Bytex via)
	{
		if (lexs.size == 1 || lexs[lexs.to].key != K.EOL)
			Lexi(K.EOL, (via, via), null); // eol at end of read
		Lexi(default, (via, via), null);
	}

	Arr<Bytex, byte, X0> bs = new((Bytex)4096); // buffer (0 based) inside read for lexi
	bool crlf; // \r\n found
	bool leadSp; // leading space
	byte indent; // indent byte, unknown: 0
	Bytex block; // each block wad via
	Bytex ni, nf, ne; // each number wad via
	Arr<int, string, X1> path = [];

	protected override void Wad(K k, Wadx wad, ref bool end, BytexJ j)
	{
		object d = null;
		if (lj.via == Bytex._l) {
			bs.Less(bs.via); path.Clear();
		}
		lj.via = j.via;
		switch (k) {

		case K.EOL:
			if (!crlf && j.size == 2) { // \r\n found
				Error(k, j, @"use LF \n eol instead of CRLF \r\n");
				crlf = true;
			}
			Lexi(k, lj, null);
			return;

		case K.SP:
			if (wad == 1)
				leadSp = j.on < 1 || read.Lex(j.on - 1) == '\n'; // maybe leading space
			if (leadSp)
				if (indent == 0)
					indent = read.Lex(j.on); // first leading space, save the indent byte
				else if (j.any && read.Lex(j.on) != indent) { // mix \s and \t
					leadSp = false; // not leading and indent unchanged
					Error(k, j, "do not mix tabs and spaces for indent"); // TODO omit this before comment ?
				}
			if (end)
				if (leadSp)
					Lexi(K.IND, lj, +lj.size << (indent == '\t' ? 2 : 0)); // 4 column each \t
				else
					Blank(k, lj, null);
			return;

		case K.COM:
			if (end)
				Blank(k, lj, null);
			return;

		case K.COMB:
			if (wad == 1) {
				block = j.via; // begin wad loc
				return;
			}
			if (j.size != block - lj.on || read.Lex(j.on) != '#') // check end wad size
				return;
			end = true;
			Blank(k, lj, null);
			return;

		case K.STRB:
			if (wad == 1) {
				block = j.via; // begin wad loc
				return;
			}
			if (j.size != block - lj.on || read.Lex(j.on) != '"') // check end wad size
				return;
			end = true; Read((block, j.on));
			break;

		case K.STR:
			if (wad == 1)
				return;
			if (!end) {
				Unesc(Read(j));
				return; // inside string
			}
			if (read.Lex(j.via - 1) == '\n') {
				Error(k, j, "eol unexpected");
				BackByte(lj.via = j.via = j.on); // next lexi will be eol
			}
			break;

		case K.DEC:
			if (wad == 2) ni = lj.size; // end of integer wad
			else if (wad == 4) nf = lj.size; // end of fraction wad
			else if (wad == 5) ne = lj.size; // end of exponent wad
			if (!end)
				return;
			Read(lj);
			d = Dec(ref k);
			break;

		case K.HEX:
			if (wad == 3) ni = lj.size; // end of integer wad
			else if (wad == 5) nf = lj.size; // end of fraction wad
			else if (wad == 6) ne = lj.size; // end of exponent wad
			if (!end)
				return;
			Read(lj);
			d = Hex(ref k);
			break;

		case K.NAME:
		case K.RUN:
			j.on = k == K.NAME ? lj.on : lj.on + 1;
			if (j.size > 40) {
				Error(k, j, "too long");
				lj.via = j.via = j.on + 40;
			}
			if (!end)
				return;
			Read(j);
			break;

		case K.PATH:
			if (wad == 1)
				return;
			var split = end || read.Lex(j.on) == '.';
			if (split) {
				if (bs.size > 40) {
					Error(K.NAME, (j.via - 1, j.via - 1), "too long");
					bs.Less(bs.size - 40);
				}
				path.Ad(Encoding.UTF8.GetString(bs.Span));
				bs.Less(bs.via);
			}
			if (!end) {
				if (!split) {
					Unesc(Read(j));
				}
				return; // inside path
			}
			if (read.Lex(j.via - 1) == '\n') {
				Error(K.NAME, j, "eol unexpected");
				BackByte(lj.via = j.via = j.on); // next lexi will be eol
			}
			k = read.Lex(lj.on) != '.' ? K.NAME : K.RUN;
			d = new Arr<int, string, X1>(path);
			break;

		default:
			if (!end) return;
			break;
		}
		Lexi(k, lj, d ?? (bs.any ? Encoding.UTF8.GetString(bs.Span) : null));
	}

	Bytex Read(BytexJ j)
	{
		var bo = bs.via; bs.More(j.size);
		read.Lexs(j, bs.Span[+bo..]);
		return bo;
	}

	void Unesc(Bytex x)
	{
		if (bs[x] != '\\')
			return;
		// unescape
		switch (bs[x + 1]) {
		case (byte)'0': bs[x++] = (byte)'\0'; break;
		case (byte)'t': bs[x++] = (byte)'\t'; break;
		case (byte)'n': bs[x++] = (byte)'\n'; break;
		case (byte)'r': bs[x++] = (byte)'\r'; break;
		case (byte)'x': bs[x++] = (byte)(Hex(x + 1) << 4 | Hex(x + 2)); break;
		case (byte)'u':
			Span<char> u = [(char)(Hex(x + 2) << 12 | Hex(x + 3) << 8 | Hex(x + 4) << 4 | Hex(x + 5))];
			x += Encoding.UTF8.GetBytes(u, bs.Span[+x..]); break;
		default: bs[x++] = bs[x]; break;
		}
		bs.Less(bs.via - x);
	}

	object Dec(ref K key)
	{
		uint v = 0; var x = Bytex.Z;
		int dot = 0, e = 0;
		if (ni == bs.via) {
			key = K.INT; // as INT
			for (; x < ni; x++)
				if (bs[x] != '_')
					if (v < 21_4748_364 || v == 21_4748_364 && bs[x] <= '8') v = v * 10 + bs[x] - '0';
					else {
						Error(key, (lj.on, lj.on + ni), "integer out of range");
						return 0;
					}
			return v;
		}
		key = K.FLOAT; // as FLOAT
		if (bs.via > 256) {
			Error(key, (lj.on, lj.on + bs.via), "float out of length");
			return 0f;
		}
		for (; x < ni; x++)
			if (bs[x] != '_')
				if (v <= 9_9999_999) v = v * 10 + bs[x] - '0';
				else dot++;
		for (x = ni + 1; x < nf; x++)
			if (bs[x] != '_')
				if (v <= 9_9999_999) (v, dot) = (v * 10 + bs[x] - '0', dot - 1);
				else break;
		if (v == 0)
			return 0f;
		if (nf < ne) {
			bool neg = bs[nf + 1] == '-';
			for (x = neg || bs[nf + 1] == '+' ? nf + 1 : nf; ++x < ne;)
				if (e <= 9_9999_999) e = e * 10 + bs[x] - '0';
				else {
					Error(key, (lj.on, lj.on + ne), "exponent out of range");
					return 0f;
				}
			if (neg)
				e = -e;
		}
		e += dot;
		if (e <= 0)
			return e < -54 ? 0f : e < -38 ? v / Exps[-e - 38] / Exps[38] : v / Exps[-e];
		float d = v * Exps[e < 39 ? e : 39];
		if (float.IsInfinity(d)) {
			Error(key, (lj.on, lj.on + bs.via), "float out of range");
			return 0f;
		}
		return d;
	}

	static readonly float[] Exps = [
		1e00f, 1e01f, 1e02f, 1e03f, 1e04f, 1e05f, 1e06f, 1e07f, 1e08f, 1e09f,
		1e10f, 1e11f, 1e12f, 1e13f, 1e14f, 1e15f, 1e16f, 1e17f, 1e18f, 1e19f,
		1e20f, 1e21f, 1e22f, 1e23f, 1e24f, 1e25f, 1e26f, 1e27f, 1e28f, 1e29f,
		1e30f, 1e31f, 1e32f, 1e33f, 1e34f, 1e35f, 1e36f, 1e37f, 1e38f, float.PositiveInfinity,
	];

	byte Hex(Bytex x) => (byte)((bs[x] & 15) + (bs[x] << 25 >> 31 & 9));

	object Hex(ref K key)
	{
		uint v = 0; var x = (Bytex)2;
		int dot = 0, e = 0;
		if (ni == bs.via) {
			key = K.INT; // as INT
			for (; x < ni; x++)
				if (bs[x] != '_')
					if (v <= 0xffff_fff) v = v << 4 | Hex(x);
					else {
						Error(key, (lj.on, lj.on + ni), "hexadecimal out of range");
						return 0;
					}
			return v;
		}
		key = K.FLOAT; // as FLOAT
		if (bs.via > 256) {
			Error(key, (lj.on, lj.on + bs.via), "float out of length");
			return 0f;
		}
		for (; x < ni; x++)
			if (bs[x] != '_')
				if (v <= 0xffff_fff) v = v << 4 | Hex(x);
				else dot++;
		for (x = ni + 1; x < nf; x++)
			if (bs[x] != '_')
				if (v <= 0xffff_fff) (v, dot) = (v << 4 | Hex(x), dot - 1);
				else break;
		if (v == 0)
			return 0f;
		if (nf < ne) {
			bool hex = (char)bs[nf] is 'x' or 'X';
			bool neg = bs[nf + 1] == '-';
			for (x = neg || bs[nf + 1] == '+' ? nf + 1 : nf; ++x < ne;)
				if (hex ? e <= 0x6fff_fff : e <= 9_9999_999)
					e = hex ? e << 4 | Hex(x) : e * 10 + bs[x] - '0';
				else {
					Error(key, (lj.on, lj.on + ni), "exponent out of range");
					return 0f;
				}
			if (neg)
				e = -e;
		}
		e += dot << 2;
		if (e <= 0)
			return e < -181 ? 0f : e < -126 ? v / Pows[-e - 126] / Pows[126] : v / Pows[-e];
		float d = v * Pows[e < 128 ? e : 128];
		if (float.IsInfinity(d)) {
			Error(key, (lj.on, lj.on + bs.via), "float out of range");
			return 0f;
		}
		return d;
	}

	static readonly float[] Pows = [.. Enumerable.Range(0, 129)
		.Select(x => BitConverter.Int32BitsToSingle(x + 127 << 23))];
}

public partial class LexIn
{
	public static IEnumerable<K> GroupEach(this K aim, bool kinds = false)
	{
		BitSet<int> ks = default;
		if (kinds) ks.Use(16);
		foreach (var key in Enum.GetValues<K>())
			if (key.InGroupAll(aim)) {
				yield return key;
				if (kinds && key.InKind() is var k and > 0)
					ks.Or(k);
			}
		if (kinds)
			foreach (var k in ks)
				yield return (K)k;
	}
}
