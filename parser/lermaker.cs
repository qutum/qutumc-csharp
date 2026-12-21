//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// lexic grammar
public partial class LexGram<K> where K : struct
{
	public readonly List1<int, Prod> prods = [];
	public class Prod : List1<Wadx, Wad>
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
		public static readonly Bytex ConBytez = new(15);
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

public partial class LerMaker<K> where K : struct
{
	readonly List1<Unitx, LerUnit<K>> units = new();
	// { null, begin unit of wad 1, first unit of next wad, ..., begin unit for lexi end }
	Arr<Wadx, Unitx, X0> firsts;
	// { null, each wad: { alts last units having next }, ... }
	Arr<Wadx, List<Unitx>, X0> lasts;
	Arr<int, Unitx, X1> backs = [];

	public LerMaker(LexGram<K> grammar, bool dumper = false)
	{
		if (grammar.prods.nil)
			throw new("No product");
		if (dumper)
			grammar.Dumper();
		_ = new LerUnit<K>(units);
		// build prod
		foreach (var prod in grammar.prods) {
			var k = prod.key;
			if (prod.nil)
				throw new($"No wad in {k}");
			// build first units
			firsts = new([Unitx.Z, units.on,
				..prod.Each().Skip(1).Select(w => new LerUnit<K>(units) { key = k, wad = w.x }.x),
				units.on]);
			foreach (var (wad, wx) in prod.Each()) {
				var first = units[firsts[wx]];
				if (wad.nil)
					throw new($"No altern in {Kw(k, wx)}");
				if (wad.head.nil) // empty alt for option wad
					if (wx == prod.on)
						throw new($"Empty altern in first wad {Kw(k)}");
					else if (wad.size == 1)
						throw new($"No byte in {Kw(k, wx)}");
					else if (wad.redo)
						throw new($"Redo empty {Kw(k, wx)}.1");
					else
						(first.go, first.how) = (firsts[wx + 1], UnitHow.match);
				else if (wad.redo) // shift read then redo wad like the begin
					if (wx == 1)
						throw new($"Redo first wad {Kw(k)}");
					else
						(first.go, first.how) = (first.x, UnitHow.mismatch);
				else // no backward cross wads
					(first.go, first.how) = (units.on, UnitHow.mismatch);
			}
			Wad(prod, k);
		}
		foreach (var u in backs)
			Back(u);
		if (dumper) Dumper(units, units.on, "");
	}

	void Wad(LexGram<K>.Prod prod, K k)
	{
		lasts = new(prod.via);
		// build wad
		foreach (var (wad, wx) in prod.Each()) {
			// build alt
			lasts[wx] = [];
			foreach (var (alt, ax) in wad.Each()) {
				var bz = (Bytex)alt.Sum(b => b.str.Length + (b.one.size > 0 ? 1 : 0));
				if (alt.nil ? ax > wad.on : bz == 0)
					throw new($"No byte in {Kw(k, wx)}.{ax}");
				if (bz > LexGram<K>.Alt.ConBytez)
					throw new($"{Kw(k, wx)}.{ax} exceeds {LexGram<K>.Alt.ConBytez} bytes");
				var u = firsts[wx];
				var ok = !alt.loop ? firsts[wx + 1] // go for match
					: wx > prod.on ? u
					: throw new($"Can not loop first wad {Kw(k)}.{ax}");
				var dup = wad.redo ? u : units.on; // error for repeat
				var bx = Bytex.Z; // build units from contents
				foreach (var c in alt) {
					for (int x = 0; x < c.str.Length; x++)
						u = Byte(c.str.AsMemory(x, 1), u, k, wx, ++bx >= bz,
							ok, c.dup && x == c.str.Length - 1 ? dup : Unitx.Z);
					if (c.one.size > 0)
						u = Byte(c.one, u, k, wx, ++bx >= bz, ok, c.dup ? dup : Unitx.Z);
				}
				if (units[u].next != null)
					lasts[wx].Add(u); // alt last unit having next
			}
			var first = units[firsts[wx]];
			if (lasts[wx - 1] != null)
				for (int b = 0; b <= 128; b++) {
					if (first.next[b].no) continue;
					for (var wy = wx - 1; lasts[wy] != null; wy--)
						if (lasts[wy].Any(last => units[last].next[b].yes))
							throw new($"{Kw(k, wx)} and {Kw(k, wy)} clash over dup");
				}
			if (wad.head.any)
				lasts[wx - 1] = null; // TODO test this
		}
	}

	Unitx Byte(ByteSet.One bs, Unitx u, K k, Wadx wx, bool end, Unitx ok, Unitx dup)
	{
		// buid next
		Unitx go; EX<UnitHow, Bytex> how;
		if (end) // is last byte of alt
			(go, how) = (ok, UnitHow.match); // match wad
		else if (dup.yes) // inside duplicate bytes
			(go, how) = (dup, UnitHow.mismatch); // mismatch to error
		else
			(go, how) = (u, Bytex.Z); // mismatch to backward
		var next = Next(k, wx, units[u], bs.Span, go, how, false);
		if (dup.yes)
			Next(k, wx, next, bs.Span, go, how, true);
		return next.x;
	}

	LerUnit<K> Next(K k, Wadx wx, LerUnit<K> u, ReadOnlySpan<char> bs,
		Unitx go, EX<UnitHow, Bytex> how, bool dup)
	{
		LerUnit<K> n = null;
		if (u.next == null)
			u.next ??= new Unitx[129];
		else {
			if (u.next[bs[0]] is var nx && nx.yes)
				n = units[nx];
			// all exist nexts must be the same
			for (int x = 1; x < bs.Length; x++)
				if (u.next[bs[x]] != nx)
					throw new($"Prefix '{bs[x]}' of {Kw(k, wx)} and {Kw(n ?? units[u.next[bs[x]]])}"
						+ " must be the same or distinct");
		}
		if (n == null) {
			n = dup ? u // duplicate bytes
				: new LerUnit<K>(units) { key = k, wad = wx, prez = bs.Length, go = go, how = how };
			for (int x = 0; x < bs.Length; x++)
				u.next[bs[x]] = n.x;
			if (dup && u.how.Is(UnitHow.match) && how.Is(UnitHow.mismatch))
				throw new($"{Kw(k, wx)} and {Kw(u)} clash over byte dup");
			if (!dup && n.how.no)
				backs.Ad(n.x);
		}
		// next exist
		else if (n.prez != bs.Length) // all already nexts must be the same
			throw new($"Prefixs of {Kw(k, wx)} and {Kw(n)}"
				+ " must be the same or distinct");
		else if (dup != (n == u)) // already exist next must not clash
			throw new($"{Kw(k, wx)} and {Kw(n)} clash over dup byte");
		else if (!dup)
			How(k, wx, n, go, how); // check for already exist next
		return n;
	}

	static void How(K k, Wadx wx, LerUnit<K> n, Unitx go, EX<UnitHow, Bytex> how)
	{
		// both match
		if (n.how.Is(UnitHow.match) && how.Is(UnitHow.match))
			throw new($"{Kw(k, wx)} and {Kw(n)} clash over match");
		// both error
		if (n.how.Is(UnitHow.mismatch) && how.Is(UnitHow.mismatch) && n.go != go)
			throw new($"{Kw(k, wx)} and {Kw(n)} clash over error");
		// error and backward
		if (n.how.Is(UnitHow.mismatch) && how.X(out _) || n.how.X(out _) && how.Is(UnitHow.mismatch))
			throw new($"{Kw(k, wx)} and {Kw(n)} clash over duplicate");
		// ok
		if (n.how.X(out _) && how.E(out _)) {
			n.key = k; n.wad = wx; n.go = go; n.how = how;
		}
		else if (n.how.Is(UnitHow.mismatch) && how.Is(UnitHow.match)) {
			n.go = go; n.how = how;
		}
	}

	(EX<UnitHow, Bytex> how, Unitx go) Back(Unitx ux)
	{
		var u = units[ux];
		if (u.how.E(out _, out var x))
			return (Bytex.l, ux);
		if (x.yes)
			return (x + 1, u.go);
		return (u.how, u.go) = Back(u.go);
	}

	public LexerNew<K> Make() => new() { us = units };

	static string Kw(LerUnit<K> u) => Kw(u.key, u.wad);
	static string Kw(K key) => Kw(key, Wadx.l);
	private static partial string Kw(K key, Wadx wad);
}
