//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

/// <summary>x is inclusive end like <see cref="IJot{X}.to"/></summary>
public interface Lexer<L> : IEnumer<(L lex, X<L> x)>, IEnum<L>
{
	IEnumerator<L> IEnumerable<L>.GetEnumerator() { while (MoveNext()) yield return Current.lex; }

	IArr<X<L>, L, X0> arr { get; }
}

// lexic token
public partial struct Lexi<K> : IJot<Bytex> where K : struct
{
	public K key;
	public BytexJ j; // jot of read: on >=0, jot of error read: on <0
	public int err; // error: <0, no error: >=0
	public object value;

	public readonly Bytex on => j.on;
	public readonly Bytex to => j.to;
	public readonly Bytex via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly Bytex size => j.size;
	public readonly BytexJ jot => j;
}

// lexic parser
// K for lexic key i.e lexeme
public partial class Lexier<K> : Lexer<Lexi<K>> where K : struct
{
	protected Lexer<byte> read;
	protected LerWad<K> wad;
	Arr<X<Lexi<K>>, Lexi<K>, X0> lexs = [];
	public List1<int, Lexi<K>> errs = []; // { error lexi }: not null, error in lexs: null

	public virtual void Dispose() { wad.Dispose(); lexs.Clear(); errs?.Clear(); }

	public IDisposable Begin(Lexer<byte> read)
	{
		Dispose();
		wad.Begin(this.read = read);
		return this;
	}

	public virtual bool MoveNext()
	{
	Read: if (!wad.MoveNext())
			return false;
		var (key, _, ok, end, _, lj) = wad.Current;
		if (ok.Is(WadOk.eor))
			return false;
		Lexi<K> l;
		if (ok.Is(WadOk.ok)) {
			if (!end)
				goto Read;
			l = new() { key = key, j = lj, value = Encoding.UTF8.GetString(read.arr.Jot(lj).Span) };
		}
		else {
			l = new() { key = key, j = lj, value = ok.X(out var b) ? (char)b : null, err = -1 };
			if (errs != null) {
				errs.Ad(l); goto Read;
			}
		}
		lexs.Ad(l);
		return true;
	}
	public (Lexi<K> lex, X<Lexi<K>> x) Current => (lexs.any ? lexs.tail : default, lexs.to);

	public IArr<X<Lexi<K>>, Lexi<K>, X0> arr => lexs;

	public Lexier(LerUnit<K> New) => wad = new(New);
}

// each unit is just before next byte or after latest byte of wad
public sealed class LerUnit<K> where K : struct
{
	internal int index;
	internal K key;
	internal Wadx wad; // first is 1
	internal int prez; // count bytes which next[byte] are this unit
	internal LerUnit<K>[] next; // [next unit of byte], byte >= 128: [128]
	internal LerUnit<K> go; // when next==null or next[byte]==null or backward
							// go.next != null, go to begin: eor or error
	internal EX<UnitHow, Bytex> how; // match: -1, mismatch to error: -3, mismatch to backward bytes: >=0
									 // no backward cross wads nor duplicate bytes

	internal LerUnit(ref int index) => this.index = ++index;
}

/// <summary>lexic wad parser; K for lexic key i.e lexeme</summary>
public partial class LerWad<K> : IEnumer<(K key, Wadx wx, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj)>
	where K : struct
{
	readonly LerUnit<K> begin;
	public Lexer<byte> read;
	protected Buf<Bytex, byte, X0> reads = new(LexGram<K>.Alt.ConBytez + 1); // { latest bytes }
	LerUnit<K> u;
	BytexJ wj; // jot of read for current wad and lexi
	Bytex lon;
	(K key, Wadx wx, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj) wad;

	public LerWad(LerUnit<K> New) => begin = New;

	public IDisposable Begin(Lexer<byte> read)
	{
		Dispose();
		this.read = read;
		return this;
	}

	// results keep available
	public virtual void Dispose()
	{
		read?.Dispose(); read = null; reads.Clear();
		wj = BytexJ.Z; lon = wj.on; wad = (default, Wadx.Z, WadOk.ok, end: true, wj, wj);
	}

	public bool MoveNext()
	{
		if (wad.ok.E(out var eor) && (eor & WadOk.eor) == WadOk.eor)
			return false;
		u = wad.end ? begin : u.go;
		wj.on = wj.via;
	Read:
		if (wj.via >= reads.via)
			if (read.MoveNext())
				reads.Ad(read.Current.lex);
			else if (u == begin) { // eor and lexi end
				wad = (default, Wadx.Z, WadOk.eor, end: true, wj, wj);
				return true;
			}
			else // eor but lexi not end
				goto Go;
		byte b = reads[wj.via];
		if (u.next[b < 128 ? b : 128] is LerUnit<K> n) { // one byte by one, even for utf
			u = n; ++wj.via;
			if (u.next != null)
				goto Read;
		}
	Go: if (u.how.X(out var x)) { // failed to greedy
			wj.via -= x; u = u.go; // backward bytes directly
		}
		if (u.how.Is(UnitHow.match)) // match a wad
			wad = (u.key, u.wad,
				WadOk.ok,
				end: u.go == begin,
				wj, (lon = u.wad == 1 ? wj.on : lon, wj.via));
		else { // error wad
			wad = (u.key, u.wad,
				wj.via >= reads.via ? WadOk.errEor : reads[wj.via],
				end: u.go == begin,
				wj, (lon = u.wad == 1 ? wj.on : lon, wj.via));
			++wj.via; // shift a byte
		}
		return true;
	}
	public (K key, Wadx wx, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj) Current => wad;

	public void End() => wad.end = true;
	public void BackByte(Bytex via) => wj.via = via <= reads.on ? via : throw new("back too much bytes");
}

public struct LerRead<L> : Lexer<L>
{
	public readonly Read<X<L>, L, X0> read;
	Read<X<L>, L, X0> s;
	public LerRead(Read<X<L>, L, X0> read) { this.read = read; s = read.Jot(default); }
	public readonly void Dispose() { }

	public bool MoveNext() => s.via < read.via && (s = read.Jot((s.on, s.via + 1)), ok: true).ok;
	public readonly (L lex, X<L> x) Current => (s.any ? s.tail : default, s.to);
	public readonly IArr<X<L>, L, X0> arr => s;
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
	public virtual void Dispose() { read?.Dispose(); lines.Clear(); lines.Ad(X<L>.Z); }

	public bool MoveNext()
	{
		var ok = read.MoveNext();
		if (ok && read.Current is var (lex, to) && int.CreateTruncating(lex) == '\n')
			lines.Ad(to + 1);
		return ok;
	}
	public (L lex, X<L> x) Current => read.Current;
	public IArr<X<L>, L, X0> arr => read.arr;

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

public static partial class Extension
{
	public static IEnumerator<(L lex, X<L> to)> Lexer<L, On>(this IEnumerable<L> read)
		where On : Const
	{
		X<L> x = On.X<X<L>>();
		foreach (var lex in read) yield return (lex, x++);
	}
}
