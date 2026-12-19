//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

public interface Lexer<L> : IEnumer<L>
{
}
public interface Lexers<L> : Lexer<L>, IEnum<L>
{
	new L Current { get; } // redefine for code search
	/// <summary>inclusive index to <see cref="Current"/>, like <see cref="IJot{X}.to"/></summary>
	X<L> to { get; }

	IRead<X<L>, L, X1> Lexs { get; }
	IEnumerator<L> IEnumerable<L>.GetEnumerator() => this;
}

public struct LerRead<L> : Lexers<L>
{
	public readonly Read<X<L>, L, X1> read;
	Read<X<L>, L, X1> s;
	public LerRead(Read<X<L>, L, X1> read) { this.read = read; s = read.Jot(Jot<X<L>>.l); }
	public readonly void Dispose() { }

	public bool MoveNext() => s.via < read.via && true._(s = read.Jot((s.on, s.to + 1)));
	public readonly L Current => s.tail;
	public readonly X<L> to => s.to;
	public readonly IRead<X<L>, L, X1> Lexs => s;
}

// lexic token
public partial struct Lexi<K> : IJot<Bytex> where K : struct
{
	public K key;
	public BytexJ j; // jot of read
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
public partial class Lexier<K> : Lexers<Lexi<K>> where K : struct
{
	protected Lexers<byte> read;
	protected LerWad<K> wad;
	Arr<X<Lexi<K>>, Lexi<K>, X1> lexs = [];
	public List1<int, Lexi<K>> errs = []; // { error lexi }: not null, error in lexs: null

	public virtual void Dispose() { wad.Dispose(); lexs.Clear(); errs?.Clear(); }

	public IDisposable Begin(Lexers<byte> read)
	{
		Dispose();
		wad.Begin(this.read = read);
		return this;
	}

	public virtual bool MoveNext()
	{
		while (wad.MoveNext()) {
			var (k, _, ok, end, _, lj) = wad.Current;
			if (ok.Is(WadOk.eor))
				return false;
			Lexi<K> l;
			if (ok.Is(WadOk.ok)) {
				if (!end)
					continue;
				l = new() { key = k, j = lj, value = Encoding.UTF8.GetString(read.Lexs.Jot(lj).Span) };
			}
			else {
				l = new() { key = k, j = lj, value = ok.X(out var b) ? (char)b : null, err = -1 };
				if (errs != null) {
					errs.Ad(l); continue;
				}
			}
			lexs.Ad(l);
			return true;
		}
		return false;
	}
	public Lexi<K> Current => lexs.tail;
	public X<Lexi<K>> to => lexs.to;

	public IRead<X<Lexi<K>>, Lexi<K>, X1> Lexs => lexs;

	public Lexier(LerUnit<K> New) => wad = new(New);
}

// each unit is just before next byte or after latest byte of wad
public sealed partial class LerUnit<K> where K : struct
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
public partial class LerWad<K> : Lexer<(K key, Wadx wad, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj)>
	where K : struct
{
	readonly LerUnit<K> begin;
	public Lexers<byte> read;
	Buf<Bytex, byte, X1> bs = new(LexGram<K>.Alt.ConBytez + 1); // { latest bytes }
	LerUnit<K> u;
	BytexJ wj; // jot of read for current wad and lexi
	Bytex lon;
	(K key, Wadx wad, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj) wad;

	public LerWad(LerUnit<K> New) => begin = New;

	public IDisposable Begin(Lexers<byte> read)
	{
		Dispose();
		this.read = read;
		return this;
	}

	// results keep available
	public virtual void Dispose()
	{
		read?.Dispose(); read = null; bs.Clear();
		wj = BytexJ.l; lon = wj.on; wad = (default, Wadx.Z, WadOk.ok, end: true, wj, wj);
	}

	public bool MoveNext()
	{
		if (wad.ok.Is(WadOk.eor))
			return false;
		u = wad.end ? begin : u.go;
		wj.on = wj.to + 1;
		for (; ; ) {
			if (wj.to >= bs.to)
				if (read.MoveNext())
					bs.Ad(read.Current);
				else if (u == begin || wad.ok.Is(WadOk.errEor)) { // eor and lexi end
					wad = (default, Wadx.Z, WadOk.eor, end: true, wj, wj);
					return true;
				}
				else // eor but lexi not end
					break;
			byte b = bs[wj.to + 1];
			if (u.next[b < 128 ? b : 128] is not LerUnit<K> n) // one byte by one, even for utf
				break;
			u = n; ++wj.to;
			if (u.next == null)
				break;
		}
		if (u.how.X(out var x)) { // failed to greedy
			wj /= x; u = u.go; // backward bytes directly
		}
		if (u.how.Is(UnitHow.match)) // match a wad
			wad = (u.key, u.wad,
				WadOk.ok,
				end: u.go == begin,
				wj, (lon = u.wad == 1 ? wj.on : lon, wj.to));
		else { // error wad
			wad = (u.key, u.wad,
				wj.to >= bs.to ? WadOk.errEor : bs[wj.to + 1],
				end: u.go == begin,
				wj, (lon = u.wad == 1 ? wj.on : lon, wj.to));
			++wj.to; // shift a byte
		}
		return true;
	}
	public (K key, Wadx wad, EX<WadOk, int> ok, bool end, BytexJ wj, BytexJ lj) Current => wad;

	public void End() => wad.end = true;
	public void BackByte(Bytex via) => wj.via = bs.on <= via ? via : throw new("back too much bytes");
}

/// <summary>1 based line and column, column is index of read inside line</summary>
public readonly struct LineCol<R, C> :
	IUnaryPlusOperators<LineCol<R, C>, int>, IAdditionOperators<LineCol<R, C>, int, LineCol<R, C>>
{
	/// <summary>index of read</summary>
	public readonly X<R> readx;
	public readonly int line;
	public readonly X<C> col;

	public LineCol(X<R> readx, int line, X<C> col) { this.readx = readx; this.line = line; this.col = col; }
	public static int operator +(LineCol<R, C> x) => +x.readx;
	public static LineCol<R, C> operator +(LineCol<R, C> a, int b) => new(a.readx + b, a.line, a.col + b);
	public LineCol<R2, C> New<R2>(X<R2> readx) => new(default(X<R2>) + +readx, line, col);
}
public class LerLine<L, J> : Lexers<L> where L : struct, INumberBase<L> where J : IJot<X<L>>
{
	Lexers<L> read;
	Func<IRead<X<J>, J, X1>> jots;
	Func<IRead<int, J, X1>> errs;
	Arr<int, X<L>, X1> lines = []; // { read.to at each line start... }

	public IDisposable Begin(Lexers<L> read, Func<IRead<X<J>, J, X1>> jots, Func<IRead<int, J, X1>> errs)
	{
		Dispose();
		this.read = read; this.jots = jots; this.errs = errs;
		return this;
	}
	public virtual void Dispose() { read?.Dispose(); lines.Clear(); lines.Ad(X<L>.l); }

	public bool MoveNext()
	{
		var ok = read.MoveNext();
		if (ok && int.CreateTruncating(read.Current) == '\n')
			lines.Ad(read.to + 1);
		return ok;
	}
	public L Current => read.Current;
	public X<L> to => read.to;
	public IRead<X<L>, L, X1> Lexs => read.Lexs;

	public LineCol<L, L> LineCol(X<L> readx)
	{
		if (!lines.BinFind(readx, out var line))
			line--;
		return new(readx, line, readx - lines[line] + 1);
	}
	public LineCol<J, L> LineCol(X<J> j) => LineCol(jots()[j].on).New(j);

	/// <summary>j for <see cref="jots"/>,
	/// or j for <see cref="errs"/>: on == -to, to == -on</summary>
	public Jot<LineCol<J, L>> LineCol(Jot<X<J>> j)
	{
		var (on, to, via) = j;
		if (j.on >= 0 ? Readj(jots(), on, to, out var rj)
					: Readj(errs(), -+to, -+on, out rj))
			return (LineCol(rj.on).New(on), .., LineCol(rj.via).New(via));
		return (new LineCol<J, L>(on, 1, X<L>.l), .., new LineCol<J, L>(via, 1, X<L>.l));
	}
	static bool Readj<R>(IRead<R, J, X1> s, R on, R to, out Jot<X<L>> readj)
		where R : IUnaryPlusOperators<R, int>, IAdditionOperators<R, int, R>
	{
		if (s.nil)
			return false._(readj = Jot<X<L>>.Z);
		if (+on > +s.to)
			return true._(readj = (s.tail.via, ^0));
		return true._(readj = (s[on].on, .., +on <= +to ? s[to].via : s[on].on));
	}
}
