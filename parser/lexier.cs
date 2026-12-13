//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// lexic token
public partial struct Lexi<K> : IJot<Bytex> where K : struct
{
	public K key;
	public JotBx j; // jot of read: on >=0, jot of error read: on <0
	public int err; // error: <0, no error: >=0
	public object value;

	public readonly Bytex on => j.on;
	public readonly Bytex to => j.to;
	public readonly Bytex via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly Bytex size => j.size;
	public readonly JotBx jot => j;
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
	public class Alt : List1<Conx, Con>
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
	public LexGram<K> this[params ReadOnlySpan<object> cons] {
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
public partial class Lexier<K, Ls> : LerArr<Lexi<K>, Ls>
	where K : struct where Ls : IArrAd<X<Lexi<K>>, Lexi<K>, X0>, new()
{
	// each unit is just before next byte or after latest byte of wad
	sealed class Unit
	{
		internal int index;
		internal K key;
		internal int wad; // first is 1
		internal int prez; // count bytes which next[byte] are this unit
		internal Unit[] next; // [next unit of byte], byte >= 128: [128]
		internal Unit go; // when next==null or next[byte]==null or backward
						  // go.next != null, go to begin: eor or error
		internal EX<UnitHow, Bytex> how; // match: -1, mismatch to error: -3, mismatch to backward bytes: >=0
										 // no backward cross wads nor duplicate bytes

		internal Unit(Lexier<K, Ls> l) => index = ++l.index;
		internal string Kw => field ??= Kw(key, wad);
	}

	readonly Unit begin;
	int index;
	protected Lexer<byte> read;
	Buf<Bytex, byte, X0> bs = new(AltBytez); // { latest bytes }
	JotBx wj; // jot of read for current wad
	protected JotBx lj; // jot of read for current lexi
	public List1<int, Lexi<K>> errs = []; // { error lexi }: not null, error in lexs: null

	public static readonly Bytex AltBytez = new(16);

	public virtual IDisposable Begin(Lexer<byte> read)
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
		bs.Clear(); wj = default; lj = (Bytex._l, Bytex._l); errs?.Clear();
	}

	public override bool Next()
	{
		if (loc.IncLess(lexs.via)) return true;
		var u = begin;
	Wad: wj.on = wj.via;
		if (lj.on == Bytex._l) lj.on = wj.on;
	Next: if (wj.via >= bs.via)
			if (read.Next())
				bs.Ad(read.Lex());
			else if (u == begin || wj.via > bs.via) {
				if (wj.via != bs.via + 2) { // eor only once
					Eor(bs.via);
					wj.via = bs.via + 2;
				}
				return loc < lexs.via;
			}
			else // eor but lexi not end
				goto Go;
		byte b = bs[wj.via];
		if (u.next[b < 128 ? b : 128] is Unit v) { // one byte by one, even for utf
			u = v; wj.via++;
			if (u.next != null)
				goto Next;
		}
	Go: var go = u.go;
		if (u.how.X(out var x)) { // failed to greedy
			if (x.no) x = BuildBack(u);
			wj.via -= x; u = u.go; go = u.go; // backward bytes directly
		}
		bool end;
		if (u.how.Is(UnitHow.match)) { // match a wad 
			end = go == begin;
			Wad(u.key, u.wad, ref end, wj);
			if (end) go = begin;
		}
		else { // error wad
			end = go == begin || wj.via >= bs.via;
			WadErr(u.key, u.wad, end, wj.via < bs.via ? bs[wj.via] : -1, wj);
			wj.via++; // shift a byte
		}
		if (end) lj = (Bytex._l, Bytex._l);
		if (go == begin && loc < lexs.via)
			return true;
		u = go;
		goto Wad;
	}

	private static Bytex BuildBack(Unit u)
	{
		var go = u.go; Bytex x;
		if (go.how.E(out _))
			u.how = x = Bytex.l;
		else
			(u.how, u.go) = (x = BuildBack(go) + 1, go.go);
		return x;
	}

	protected void BackByte(Bytex via)
	{
		if (via <= bs.on)
			throw new("back too much bytes");
		wj.via = via;
	}

	// make each wad of a lexi
	protected virtual void Wad(K key, int wad, ref bool end, JotBx j)
	{
		if (end) {
			lj.via = j.via;
			Span<byte> s = lj.size <= 1024 ? stackalloc byte[+lj.size] : new byte[+lj.size];
			read.Lexs(lj, s);
			Lexi(key, lj, Encoding.UTF8.GetString(s));
		}
	}

	// error wad; eor: Byte < 0
	protected virtual void WadErr(K key, int wad, bool end, int Byte, JotBx j)
	{
		Error(key, j, Byte >= 0 ? (char)Byte : null);
	}

	protected void Lexi(K key, JotBx j, object value) => Add(new() { key = key, j = j, value = value });
	protected void Error(K key, JotBx j, object value)
	{
		var l = new Lexi<K> { key = key, j = j, value = value, err = -1 };
		if (errs != null) errs.Ad(l); else Add(l);
	}

	// exclusive loc via end of read
	protected virtual void Eor(Bytex via) { }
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
				// { null, each wad: { alts last units having next }, ... }
				var lasts = new List<Unit>[prod.size + 1];
				// { null, begin unit of wad 1, first unit of next wad, ..., begin unit for lexi end }
				Unit[] firsts = [null, begin,
					..prod.Each().Skip(1).Select(w => new Unit(ler) { key = k, wad = w.x }),
					begin];
				foreach (var (wad, wx) in prod.Each()) {
					var first = firsts[wx];
					if (wad.nil)
						throw new($"No altern in {Kw(k, wx)}");
					if (wad.head.nil) // empty alt for option wad
						if (wx == 1) throw new($"Empty altern in first wad {Kw(k, 1)}");
						else if (wad.size == 1) throw new($"No byte in {Kw(k, wx)}");
						else if (wad.redo) throw new($"Redo empty {Kw(k, wx)}.1");
						else { first.go = firsts[wx + 1]; first.how = UnitHow.match; }
					else if (wad.redo) // shift read then redo wad like the begin
						if (wx == 1) throw new($"Redo first wad {Kw(k, 1)}");
						else { first.go = first; first.how = UnitHow.mismatch; }
					else // no backward cross wads
						{ first.go = begin; first.how = UnitHow.mismatch; }
				}
				// build wad
				foreach (var (wad, wx) in prod.Each()) {
					// build alt
					lasts[wx] = [];
					foreach (var (alt, ax) in wad.Each()) {
						var bz = (Bytex)alt.Sum(b => b.str.Length + (b.one.size > 0 ? 1 : 0));
						if (alt.nil ? ax > 1 : bz == 0)
							throw new($"No byte in {Kw(k, wx)}.{ax}");
						if (bz > AltBytez)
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
			var go = u; UnitHow how = default; // mismatch to backward
			if (end) // is last byte of alt
				(go, how) = (ok, UnitHow.match); // match wad
			else if (dup != null) // inside duplicate bytes
				(go, how) = (dup, UnitHow.mismatch); // mismatch to error
			var next = Next(k, wad, u, bs.Span, go, how, false);
			if (dup != null)
				Next(k, wad, next, bs.Span, go, how, true);
			u = next;
		}

		Unit Next(K key, int wad, Unit u, ReadOnlySpan<char> bs, Unit go, UnitHow how, bool dup)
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
					: new Unit(ler) { key = key, wad = wad, prez = bs.Length, go = go, how = how };
				for (int x = 0; x < bs.Length; x++)
					u.next[bs[x]] = n;
				if (dup && u.how.Is(UnitHow.match) && how == UnitHow.mismatch)
					throw new($"{Kw(key, wad)} and {u.Kw} clash over byte dup");
			}
			else if (n.prez != bs.Length) // all already nexts must be the same
				throw new($"Prefixs of {Kw(key, wad)} and {n.Kw}"
					+ " must be the same or distinct");
			else if (dup != (n == u)) // already exist next must not clash
				throw new($"{Kw(key, wad)} and {n.Kw} clash over dup byte");
			else if (!dup)
				How(key, wad, n, go, how); // check for already exist next
			return n;
		}

		static void How(K key, int wad, Unit u, Unit go, UnitHow how)
		{
			// both match
			if (u.how.Is(UnitHow.match) && how == UnitHow.match)
				throw new($"{Kw(key, wad)} and {u.Kw} clash over match");
			// both error
			if (u.how.Is(UnitHow.mismatch) && how == UnitHow.mismatch && u.go != go)
				throw new($"{Kw(key, wad)} and {u.Kw} clash over error");
			// error and backward
			if (u.how.Is(UnitHow.mismatch) && how == default || u.how.Is(Bytex.Z) && how == UnitHow.mismatch)
				throw new($"{Kw(key, wad)} and {u.Kw} clash over duplicate");
			// ok
			if (u.how.Is(Bytex.Z) && how != default) {
				u.key = key; u.wad = wad; u.go = go; u.how = how;
			}
			else if (u.how.Is(UnitHow.mismatch) && how == UnitHow.match) {
				u.go = go; u.how = how;
			}
		}
	}
}

public struct XAlt { }
public struct XAltCon { }
