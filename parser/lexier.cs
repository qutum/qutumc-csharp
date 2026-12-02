//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
// alt index
global using Altx = qutum.parser.X<qutum.parser.XAlt>;
// alt.con index
global using Conx = qutum.parser.X<qutum.parser.XAltCon>;
// key ordinal index
global using Kordx = qutum.parser.X<char>;
// name ordinal index
global using Nordx = qutum.parser.X<ushort>;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace qutum.parser;

// lexic token
public partial struct Lexi<K> where K : struct
{
	public K key;
	public JotBx j; // jot of read: on >=0, jot of error read: on <0
	public int err; // error: <0, no error: >=0
	public object value;
}

// lexic grammar
public partial class LexGram<K> where K : struct
{
	public readonly List1<int, Prod> prods = [];
	public class Prod : List1<int, Wad>
	{
		public K key;
	}
	public class Wad : List1<Altx, Alt>
	{
		// skip mismatched read then redo this wad
		public bool redo;
	}
	public class Alt : List<Conx, Con>
	{
		// match then loop wad
		public bool loop;
	}
	public struct Con
	{
		// byte sequence
		public string str;
		// one byte set
		public ByteSet.One one;
		// duplicate latest byte of sequence, or duplicate latest one byte of set
		public bool dup;
	}

	// add a product with key
	public LexGram<K> k(K key) { prods.Ad(new() { key = key }); return this; }
	// add a wad to latest product
	public LexGram<K> w { get { prods.tail.Ad([]); return this; } }
	// add a redo wad to latest Prod
	public LexGram<K> redo { get { prods.tail.Ad(new() { redo = true }); return this; } }
	// add a altern to latest wad
	// string : byte sequence, ByteSet.One : one byte set, .. : duplicate
	public LexGram<K> this[params object[] cons] {
		get {
			Alt a = [];
			prods.tail.tail.Ad(a);
			foreach (var c in cons)
				if (c is Range) a.tail.dup = true;
				else if (c is string str) a.Ad(new() { str = str });
				else if (c is ByteSet.One one) a.Ad(new() { str = "", one = one });
				else throw new($"wrong altern content {c?.GetType()}");
			return this;
		}
	}
	// mark latest altern loop
	public LexGram<K> loop { get { prods.tail.tail.tail.loop = true; return this; } }
}

public class Lexier<K> : Lexier<K, Arr<X<Lexi<K>>, Lexi<K>, X0>> where K : struct
{
	public Lexier(LexGram<K> grammar, bool dumpGram = false) : base(grammar, dumpGram) { }
}

// lexic parser
// K for lexic key i.e lexeme
public partial class Lexier<K, Ls> : LexierArr<K, Ls>
	where K : struct where Ls : IArr<X<Lexi<K>>, Lexi<K>, X0>, new()
{
	// each unit is just before next byte or after latest byte of wad
	sealed class Unit
	{
		internal int id;
		internal K key;
		internal int wad; // first is 1
		internal int prez; // count bytes which next[byte] are this unit
		internal Unit[] next; // [next unit of byte], byte >= 128: [128]
		internal Unit go; // when next==null or next[byte]==null or backward
						  // go.next != null, go to begin: eor or error
		internal int mode; // match: -1, mismatch to error: -3, mismatch to backward bytes: >=0
						   // no backward cross wads nor duplicate bytes

		internal Unit(Lexier<K, Ls> l) => id = l.uid++;
		internal string Kw => field ??= Kw(key, wad);
	}

	readonly Unit begin;
	int uid;
	protected Lexer<byte, byte> read;
	Bytex bz; // total bytes got
	readonly Arr<Bytex, byte, X0> bytes = new((Bytex)AltBytez + 1); // {latest bytes}[read.loc & AltBytez]
	JotBx bj; // jot of read for each wad
	protected Bytex lon; // read.loc for current lexi

	public const int AltBytez = 15;
	ref byte Byte(Bytex x) => ref bytes.s[+x & AltBytez];

	public virtual IDisposable Begin(Lexer<byte, byte> read)
	{
		Dispose();
		this.read = read;
		return this;
	}

	// results keep available
	public override void Dispose()
	{
		base.Dispose();
		read?.Dispose(); read = null;
		bz = Bytex.Z; bj = default; lon = Bytex.No;
	}

	public override bool Next()
	{
		if (loc.IncLess(+lexs.via)) return true;
		var u = begin; byte b;
	Wad: bj.on = bj.via;
	Next: if (bj.via >= bz)
			if (read.Next()) {
				b = Byte(bz++) = read.Lex();
				if (b == '\n')
					lines.Add(bz);
			}
			else if (u == begin || bj.via > bz) {
				if (bz.yes) {
					Eor(bz); // call only once
					bz = Bytex.No;
				}
				return loc < lexs.via;
			}
			else // eor but lexi not end
				goto Go;
		b = Byte(bj.via);
		if (u.next[b < 128 ? b : 128] is Unit v) { // one byte by one, even for utf
			u = v; bj.via++;
			if (u.next != null)
				goto Next;
		}
	Go: var go = u.go;
		if (u.mode >= 0) { // failed to greedy
			if (u.mode == 0)
				BuildBack(u);
			bj.via -= u.mode; u = u.go; go = u.go; // backward bytes directly
		}
		if (u.mode == -1) { // match a wad 
			var e = go == begin;
			Wad(u.key, u.wad, ref e, bj);
			if (e) go = begin;
		}
		else { // error wad
			WadErr(u.key, u.wad, go == begin || bj.via >= bz,
				bj.via < bz ? Byte(bj.via) : -1, bj);
			bj.via++; // shift a byte
		}
		if (go == begin && loc < lexs.via)
			return true;
		u = go;
		goto Wad;
	}

	private static void BuildBack(Unit u)
	{
		var go = u.go;
		if (go.mode < 0) u.mode = 1;
		else {
			BuildBack(go); u.mode = go.mode + 1; u.go = go.go;
		}
	}

	protected void BackByte(Bytex via)
	{
		if (via < bz - AltBytez)
			throw new("back too much bytes");
		bj.via = via;
	}

	// make each wad of a lexi
	protected virtual void Wad(K key, int wad, ref bool end, JotBx j)
	{
		if (lon.no) lon = j.on;
		if (end) {
			JotBx lj = (lon, j.via);
			Span<byte> s = +lj.size <= 1024 ? stackalloc byte[+lj.size] : new byte[+lj.size];
			read.Lexs(lj, s);
			Lexi(key, lj, Encoding.UTF8.GetString(s));
			lon = Bytex.No;
		}
	}

	// error wad. eor: Byte < 0
	protected virtual void WadErr(K key, int wad, bool end, int Byte, JotBx j)
	{
		if (lon.no) lon = j.on;
		Error(key, j, Byte >= 0 ? (char)Byte : null);
		if (end) lon = Bytex.No;
	}

	protected void Lexi(K key, JotBx j, object value) => Add(new() { key = key, j = j, value = value });
	protected void Error(K key, JotBx j, object value)
	{
		var l = new Lexi<K> { key = key, j = j, value = value, err = -1 };
		if (errs != null) errs.Add(l); else Add(l);
	}

	// exclusive loc via end of read
	protected virtual void Eor(Bytex via) { }
}

public abstract class LexierArr<K, Ls> : Lexer<K, Lexi<K>>
	where K : struct where Ls : IArr<X<Lexi<K>>, Lexi<K>, X0>, new()
{
	protected X<Lexi<K>> loc; // lexs size, current loc
	protected Ls lexs;
	public List<Bytex> lines = []; // [0, read.loc after eol...], assume read.loc is byte index
	public List<Lexi<K>> errs = []; // [error lexi]: not null, error in lexs: null

	public virtual void Dispose()
	{
		loc = X<Lexi<K>>.No; lexs = [];
		lines.Clear(); lines.Add(Bytex.Z); errs?.Clear();
	}

	protected void Add(Lexi<K> lex) => lexs = (Ls)lexs._Add(lex);

	public abstract bool Next();
	public X<Lexi<K>> Loc() => loc;
	public Lexi<K> Lex() => lexs[loc];
	public Lexi<K> Lex(X<Lexi<K>> loc) => lexs[loc];

	public bool Is(K aim) => Is(lexs[loc].key, aim);
	public bool Is(X<Lexi<K>> loc, K aim) => Is(Lex(loc).key, aim);
	public virtual bool Is(K key, K aim) => aim.Equals(key);

	public Span<Lexi<K>> Lexs(Jot<X<Lexi<K>>> j, Span<Lexi<K>> s)
	{
		lexs.Jot(j).CopyTo(s); return s;
	}
	public IEnumerable<Lexi<K>> Lexs(Jot<X<Lexi<K>>> j) => lexs.Jot(j);

	public static IEnumerable<K> Keys_(string keys) => [Enum.Parse<K>(keys)];
	public IEnumerable<K> Keys(string keys) => Keys_(keys);

	// first line and column are 1, column is byte index inside line
	public (int line, int col) LineCol(Bytex readLoc)
	{
		var line = lines.BinarySearch(readLoc);
		line = (line ^ line >> 31) + (~line >>> 31);
		return (line, +readLoc - +lines[line - 1] + 1);
	}
	public (int line, int col) LineCol(X<Lexi<K>> loc) => LineCol(Lex(loc).j.on);

	// first line and column are 1, column is byte index inside line, error: ~err index
	public (Jot line, Jot col) LineCol(Jot<X<Lexi<K>>> jot)
	{
		if (lexs.nil)
			return default;
		var (on, _, via) = jot; Bytex bo, bv;
		if (on.zpos) {
			bo = on < lexs.via ? Lex(on).j.on : Lex(on - 1).j.via;
			bv = on < via ? Lex(via - 1).j.via.Max(bo) : bo;
		}
		else {
			on = ~on; via = ~via;
			bo = +on < errs.Count ? errs[+on].j.on : errs[+on - 1].j.via;
			bv = on < via ? errs[+via - 1].j.via.Max(bo) : bo;
		}
		var (lo, co) = LineCol(bo); var (lt, cv) = LineCol(bv);
		return ((lo, lt, ..), (co, cv));
	}
}

public partial class Lexier<K, Ls>
{
	internal static partial string Kw(K key, int wad);

	public Lexier(LexGram<K> grammar, bool dumpGram = false)
		=> begin = new Build(this).Do(grammar, dumpGram);

	class Build(Lexier<K, Ls> ler)
	{
		internal Unit Do(LexGram<K> grammar, bool dump)
		{
			if (grammar.prods.nil)
				throw new("No product");
			if (dump)
				grammar.Dump();
			var begin = new Unit(ler);
			// build prod
			foreach (var prod in grammar.prods) {
				var k = prod.key;
				if (prod.nil) throw new($"No wad in {k}");
				// alts last units having next, of each wad
				var lasts = new List<Unit>[prod.size + 1];
				// first unit of each wad
				Unit[] firsts = [null, begin, // for lexi begin
					..prod.Each().Skip(1).Select(w => new Unit(ler) { key = k, wad = w.x }),
					begin]; // for lexi end
				foreach (var (wad, wx) in prod.Each()) {
					var first = firsts[wx];
					if (wad.nil)
						throw new($"No altern in {Kw(k, wx)}");
					if (wad.head.nil) // empty alt for option wad
						if (wx == 1) throw new($"Empty altern in first wad {Kw(k, 1)}");
						else if (+wad.size == 1) throw new($"No byte in {Kw(k, wx)}");
						else if (wad.redo) throw new($"Redo empty {Kw(k, wx)}.1");
						else { first.go = firsts[wx + 1]; first.mode = -1; }
					else if (wad.redo) // shift read then redo wad like the begin
						if (wx == 1) throw new($"Redo first wad {Kw(k, 1)}");
						else { first.go = first; first.mode = -3; }
					else // no backward cross wads
						{ first.go = begin; first.mode = -3; }
				}
				// build wad
				foreach (var (wad, wx) in prod.Each()) {
					// build alt
					lasts[wx] = [];
					foreach (var (alt, ax) in wad.Each()) {
						var bz = (Bytex)alt.Sum(b => b.str.Length + (b.one.size > 0 ? 1 : 0));
						if (alt.nil ? ax > Altx.l : bz.zero)
							throw new($"No byte in {Kw(k, wx)}.{ax}");
						if (+bz > AltBytez)
							throw new($"{Kw(k, wx)}.{ax} exceeds {AltBytez} bytes");
						var u = firsts[wx];
						var ok = !alt.loop ? firsts[wx + 1] // go for match
							: wx > 1 ? u : throw new($"Can not loop first wad {Kw(k, 1)}.{ax}");
						var dup = wad.redo ? u : begin; // error for repeat
						var bx = Bytex.Z; // build units from contents
						foreach (var c in alt) {
							for (int x = 0; x < c.str.Length; x++)
								Byte(c.str.AsMemory(x, 1), ref u, k, wx, ++bx >= bz, ok,
									c.dup && x == c.str.Length - 1 ? dup : null);
							if (c.one.size > 0)
								Byte(c.one, ref u, k, wx, ++bx >= bz, ok, c.dup ? dup : null);
						}
						if (u.next != null)
							lasts[wx].Add(u); // alt last unit having next
					}
					var first = firsts[wx];
					if (lasts[wx - 1] != null)
						for (int b = 0; b <= 128; b++) {
							if (first.next[b] == null) continue;
							for (int wy = wx - 1; lasts[wy] != null; wy--)
								if (lasts[wy].Any(last => last.next[b] != null))
									throw new($"{Kw(k, wx)} and {Kw(k, wy)} clash over dup");
						}
					if (wad.head.any)
						lasts[wx - 1] = null; // TODO test this
				}
			}
			if (dump) Dump(begin, "");
			return begin;
		}

		void Byte(ByteSet.One bs, ref Unit u, K k, int wad, bool end, Unit ok, Unit dup)
		{
			// buid next
			var go = u; var mode = 0; // mismatch to backward
			if (end) // is last byte of alt
				{ go = ok; mode = -1; } // match wad
			else if (dup != null) // inside duplicate bytes
				{ go = dup; mode = -3; } // mismatch to error
			var next = Next(k, wad, u, bs.Span, go, mode, false);
			if (dup != null)
				Next(k, wad, next, bs.Span, go, mode, true);
			u = next;
		}

		Unit Next(K key, int wad, Unit u, ReadOnlySpan<char> bs, Unit go, int mode, bool dup)
		{
			Unit n = u.next?[bs[0]];
			if (u.next == null)
				u.next = new Unit[129];
			else
				// all exist nexts must be the same
				for (int x = 1; x < bs.Length; x++)
					if (u.next[bs[x]] != n)
						throw new($"Prefix '{bs[x]}' of {Kw(key, wad)} and {(n ?? u.next[bs[x]]).Kw}"
							+ " must be the same or distinct");
			if (n == null) {
				n = dup ? u // duplicate bytes
					: new Unit(ler) { key = key, wad = wad, prez = bs.Length, go = go, mode = mode };
				for (int x = 0; x < bs.Length; x++)
					u.next[bs[x]] = n;
				if (dup && u.mode == -1 && mode == -3)
					throw new($"{Kw(key, wad)} and {u.Kw} clash over byte dup");
			}
			else if (n.prez != bs.Length) // all already nexts must be the same
				throw new($"Prefixs of {Kw(key, wad)} and {n.Kw}"
					+ " must be the same or distinct");
			else if (dup != (n == u)) // already exist next must not clash
				throw new($"{Kw(key, wad)} and {n.Kw} clash over dup byte");
			else if (!dup)
				Mode(key, wad, n, go, mode); // check mode for already exist next
			return n;
		}

		static void Mode(K key, int wad, Unit u, Unit go, int mode)
		{
			if (u.mode + mode == -2) // both match
				throw new($"{Kw(key, wad)} and {u.Kw} clash over match");
			if (u.mode + mode == -6 && u.go != go) // both error
				throw new($"{Kw(key, wad)} and {u.Kw} clash over error");
			if (u.mode + mode == -3) // error and backward
				throw new($"{Kw(key, wad)} and {u.Kw} clash over duplicate");
			if (u.mode == 0 && mode != 0) {
				u.key = key; u.wad = wad; u.go = go; u.mode = mode;
			}
			else if (u.mode == -3 && mode == -1) {
				u.go = go; u.mode = mode;
			}
		}
	}
}

public struct XAlt { }
public struct XAltCon { }
