//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

/// <summary>typed index, _ for name only, actual value is int</summary>
public readonly partial struct X<_> : IUnaryPlusOperators<X<_>, int>,
	IAdditionOperators<X<_>, int, X<_>>, ISubtractionOperators<X<_>, int, X<_>>,
	IComparisonOperators<X<_>, X<_>, bool>, IComparable<X<_>>
{
	readonly int x;
	/// <summary>!= 0</summary>
	public readonly bool yes => x != 0;
	/// <summary>== 0</summary>
	public readonly bool no => x == 0;
	/// <summary>0</summary>
	public static readonly X<_> Z = default;
	/// <summary>1</summary>
	public static readonly X<_> l = Z + 1;
	/// <summary>-1</summary>
	public static readonly X<_> _l = Z - 1;

	/// <summary>int index to this index</summary>
	public X(int x) => this.x = x;
	/// <summary>int index to this index</summary>
	public static explicit operator X<_>(int x) => new(x);
	/// <summary>int string</summary>
	public override readonly string ToString() => x.ToString();

	/// <summary>this index to int index</summary>
	public static int operator +(X<_> a) => a.x;
	public static X<_> operator +(X<_> a, X<_> b) => new(a.x + b.x);
	public static X<_> operator -(X<_> a, X<_> b) => new(a.x - b.x);
	public static X<_> operator +(X<_> a, int b) => new(a.x + b);
	public static X<_> operator -(X<_> a, int b) => new(a.x - b);
	public static X<_> operator ++(X<_> a) => a += 1;
	public static X<_> operator --(X<_> a) => a -= 1;
	public static bool operator ==(X<_> a, X<_> b) => a.x == b.x;
	public static bool operator !=(X<_> a, X<_> b) => a.x != b.x;
	public static bool operator <(X<_> a, X<_> b) => a.x < b.x;
	public static bool operator <=(X<_> a, X<_> b) => a.x <= b.x;
	public static bool operator >(X<_> a, X<_> b) => a.x > b.x;
	public static bool operator >=(X<_> a, X<_> b) => a.x >= b.x;
	public static bool operator ==(X<_> a, int b) => a.x == b;
	public static bool operator !=(X<_> a, int b) => a.x != b;
	public static bool operator <(X<_> a, int b) => a.x < b;
	public static bool operator <=(X<_> a, int b) => a.x <= b;
	public static bool operator >(X<_> a, int b) => a.x > b;
	public static bool operator >=(X<_> a, int b) => a.x >= b;
	public readonly int CompareTo(X<_> that) => x - that.x;
	public override readonly bool Equals(object obj) => obj is X<_> x && this.x == x.x;
	public override readonly int GetHashCode() => x;
}

/// <summary>jot of data, [on,to] inclusive end, [on,via) exclusive end</summary>
/// <typeparam name="X">typed index (or int)</typeparam>
public interface IJot<X> where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>index on head, [on]==head</summary>
	X on { get; }
	/// <summary>inclusive index to tail, tail==[to], to==via-1</summary>
	X to { get; }
	/// <summary>exclusive index via tail, tail==[via-1], via==to+1</summary>
	X via { get; }
	/// <summary>not empty, on &lt;= to, on &lt; via, also size > 0 if no overflow</summary>
	bool any { get; }
	/// <summary>empty, on > to, on >= via, also size &lt;= 0 if no overflow</summary>
	bool nil { get; }
	/// <summary>to - on + 1, via - on, may overflow, size==via if on==0, size==to if on==1</summary>
	X size { get; }

	/// <summary>(<see cref="on"/>, <see cref="via"/>)</summary>
	Jot<X> jot { get; }
}
/// <summary>jot of data, [on,to] inclusive end, [on,via) exclusive end, default size is 0 or 1</summary>
/// <typeparam name="X">typed index (or int)</typeparam>
public partial struct Jot<X> : IJot<X>, IEnum<X>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	X o;
	/// <summary>should not be int.MaxValue since via=to+1 overflow, default size 1</summary>
	X t;
	static X T(X o, X t) { int z = checked(+t + 1) - +o; _ = checked((uint)z); return t; }
	static X V(X o, X v) { var t = checked(v + -1); int z = +v - +o; _ = checked((uint)z); return t; }

	public X on { readonly get => o; set => o = value; }
	public X to { readonly get => t; set => t = T(o, value); }
	public X via { readonly get => t + 1; set => t = V(o, value); }
	public readonly bool any => +o <= +t;
	public readonly bool nil => +o > +t;
	public readonly X size => t + (1 - +o);
	public readonly Jot<X> jot => this;
	public readonly Range range => +o..(+t + 1);
	public readonly void Deconstruct(out X on, out X to, out X via) => (on, to, via) = (o, t, t + 1);

	/// <summary>[0,-1,0), size 0</summary>
	public static readonly Jot<X> Z = new() { o = default, t = default(X) + -1 };
	/// <summary>[1,0,1), size 0</summary>
	public static readonly Jot<X> l = new() { o = default(X) + 1, t = default };

	public static implicit operator Jot<X>((X on, X to) j) => new() { o = j.on, t = T(j.on, j.to) };
	public static implicit operator Jot<X>((X on, Range, X via) j) => new() { o = j.on, t = V(j.on, j.via) };
	public static implicit operator Jot<X>((X on, Index z) j)
		=> (j.on, .., checked(j.on + (j.z.IsFromEnd ? j.z.Value : throw new())));
	public static explicit operator Jot<int>(Jot<X> j) => new() { o = +j.o, t = +j.t };
	public static explicit operator Jot<X>(Jot<int> j) => new() { o = Z.o + j.o, t = Z.o + j.t };
	public static Jot<X> operator +(Jot<X> a, X x) => (checked(a.o + +x), a.t + +x);
	public static Jot<X> operator -(Jot<X> a, X x) => (checked(a.o + -+x), a.t + -+x);

	/// <summary>0 based</summary>
	public readonly int At(int x, long via = 0)
	{
		long at = +o + (long)(uint)x; if (at > +t + via) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>0 based backward</summary>
	public readonly int AtBack(int x, long via = 0)
	{
		long at = +t + via - (long)(uint)+x;
		if (at < +o) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>0 based</summary>
	public readonly Jot At(Jot<X> In) => (At(+In.o, 1), .., At(+In.t + 1, 1));

	/// <summary>enumerate a copy of this jot</summary>
	public readonly IEnumerator<X> GetEnumerator() { for (X x = o; +x <= +t; x += 1) yield return x; }
}

/// <summary>array jot at typed index (or int); X: typed index; On: which based</summary>
public interface IRead<X, D, On> : IJot<X>, IEnum<D>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary><see cref="On.I"/> based <see cref="IJot{X}.jot"/></summary>
	new Jot<X> jot { get; }

	/// <summary>read at typed index of <see cref="jot"/></summary>
	D this[X x] { get; }
	/// <summary>read head, ==[on]</summary>
	D head { get; }
	/// <summary>read tail, ==[to]</summary>
	D tail { get; }
	/// <summary>read at <see cref="On.I"/> based backward typed index, ==[to-(x-On.I)]</summary>
	D Tail(X x);

	/// <summary>0 based span of array jot for read, and check jot</summary>
	ReadOnlySpan<D> Span { get; }
	/// <summary>array with <see cref="On.I"/> based jot of <see cref="jot"/></summary>
	IRead<X, D, On> Jot(Jot<X> j);
	IRead<X, D, ON> AsOn<ON>() where ON : Const;
}
public interface IArr<X, D, On> : IRead<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>read or write at typed index of <see cref="jot"/></summary>
	new ref D this[X x] { get; }
	/// <summary>read or write head, ==[on]</summary>
	new ref D head { get; }
	/// <summary>read or write tail, ==[to]</summary>
	new ref D tail { get; }
	/// <summary>read or write at <see cref="On.I"/> based backward typed index, ==[to-(x-On.I)]</summary>
	new ref D Tail(X x);
	D IRead<X, D, On>.this[X x] => this[x];
	D IRead<X, D, On>.head => head;
	D IRead<X, D, On>.tail => tail;
	D IRead<X, D, On>.Tail(X x) => Tail(x);

	IArr<X, D, On> Ad(D d);
	/// <inheritdoc cref="IRead{X, D, On}.Jot(Jot{X})"/>
	new IArr<X, D, On> Jot(Jot<X> j);
	IRead<X, D, On> IRead<X, D, On>.Jot(Jot<X> j) => Jot(j);
}

/// <summary>read array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Read<X, D, On> : IRead<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array 0 head 0 based, may large than jot</summary>
	readonly ReadOnlyMemory<D> s;
	/// <summary>jot of <see cref="s"/>, 0 head 0 based</summary>
	Jot<X> j;

	/// <summary><see cref="On.I"/> based</summary>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.I
	public readonly X via => j.size + On.I; // j.via - j.on + On.I
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, to);

	public readonly D this[X x] => s.Span[j.At(+x - On.I)];
	/// <summary>read at head, ==[on]</summary>
	public readonly D head => s.Span[j.any ? +j.on : throw new ArithmeticException()];
	public readonly D tail => s.Span[j.any ? +j.to : throw new ArithmeticException()];
	public readonly D Tail(X x) => s.Span[j.AtBack(+x - On.I)];

	static readonly ReadOnlyMemory<D> empty = On.I == 0 ? [] : new D[On.I]; // for Span
	/// <summary>empty array</summary>
	public Read() { s = empty; j = Jot<X>.Z; } // used by Read s = []
	/// <summary>new array with size, jot is full</summary>
	public Read(X size) : this(+size > 0 ? new D[+size] : empty) { }
	/// <summary>new array with an actual one, jot is full</summary>
	public Read(ReadOnlyMemory<D> s) { this.s = s; j = (default(X), ^s.Length); }
	/// <summary>new array with an actual one, jot is full</summary>
	public Read(D[] s) : this(s.AsMemory()) { }
	/// <summary>new array with size and jot</summary>
	public Read(X size, Jot<X> j) : this(+size > 0 ? new D[+size] : empty, j) { }
	/// <summary>array with an actual one and jot</summary>
	Read(ReadOnlyMemory<D> s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	public readonly ReadOnlySpan<D> Span => s.Span.Slice(+j.on, +j.size);
	/// <inheritdoc cref="IRead{X, D, On}.Jot(Jot{X})"/>
	public readonly Read<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.X<X>()));
	public readonly IRead<X, D, ON> AsOn<ON>() where ON : Const => new Read<X, D, ON>(s, j);
	readonly IRead<X, D, On> IRead<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s.Span[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x <= +j.to; x++) yield return (s.Span[x], o + x);
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(D v)
		=> Span.BinarySearch(v, Comparer<D>.Default) is var x && x >= 0
			? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(D v, out X x)
		=> Span.BinarySearch(v, Comparer<D>.Default) is var y && y >= 0
			? true._(x = on + y) : false._(x = on + ~y);
}

/// <summary>array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array may large than jot, 0 based <see cref="On.I"/> default head for debug</summary>
	D[] s;
	/// <summary>jot of <see cref="s"/>, <see cref="On.I"/> head 0 based</summary>
	Jot<X> j;

	/// <summary><see cref="On.I"/> based</summary>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.I
	public readonly X via => j.size + On.I; // j.via - j.on + On.I
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, to);

	public readonly ref D this[X x] => ref s[j.At(+x - On.I)];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref D head => ref s[j.any ? +j.on : throw new ArithmeticException()];
	public readonly ref D tail => ref s[j.any ? +j.to : throw new ArithmeticException()];
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I)];

	static readonly D[] empty = On.I == 0 ? [] : new D[On.I]; // for Span
	/// <summary>empty array</summary>
	public Arr() { s = empty; j = On.J<X>(); } // used by Arr s = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new D[+size + On.I] : empty) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr(IEnumerable<D> s) : this(On.I == 0 ? [.. s] : On.I == 1 ? [default, .. s]
		: throw new NotSupportedException(typeof(On).Name))
	{ }
	/// <summary>new array with an actual one, jot is full</summary>
	public Arr(D[] s) { this.s = s; j = (On.X<X>(), ^(s.Length - On.I)); } // if len < On throw
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new D[+size + On.I] : empty, j) { }
	/// <summary>array with an actual one and jot</summary>
	Arr(D[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	/// <summary>add a data after tail, resize the actual array if required; implicit 'ref this'</summary>
	public Arr<X, D, On> Ad(D d)
	{
		More(default(X) + 1); s[+j.to] = d;
		return this;
	}
	IArr<X, D, On> IArr<X, D, On>.Ad(D d) => Ad(d);
	/// <summary>extend jot for more data after tail; implicit 'ref this'</summary>
	public Arr<X, D, On> More(X z)
	{
		_ = checked((uint)+z);
		if (+(j.via += +z) > s.Length)
			Array.Resize(ref s, Math.Max(+j.via, s.Length + s.Length >> 2) + 4095 & ~4095);
		return this;
	}
	/// <summary>shrink jot for less data before tail; implicit 'ref this'</summary>
	public Arr<X, D, On> Less(X z) { _ = checked((uint)+z); j.to += -+z; return this; }
	/// <summary>drop a data, move data else; implicit 'ref this'</summary>
	public Arr<X, D, On> Drop(X x) => Drop((x, x));
	/// <summary>drop jot of data, move data else; implicit 'ref this'</summary>
	public Arr<X, D, On> Drop(Jot<X> j)
	{
		if (j.nil) return this;
		j = (Jot<X>)this.j.At(j - On.X<X>());
		Array.Copy(s, +j.via, s, +j.on, +this.j.to - +j.to);
		this.j.to += -+j.size;
		return this;
	}
	/// <summary>drop all data, zero jot; implicit 'ref this'</summary>
	public Arr<X, D, On> Clear()
	{
		if (s.Length > 1024) { s = empty; j = On.J<X>(); }
		else { Span.Clear(); j.via = j.on; }
		return this;
	}

	/// <summary>0 based span of array jot for read and write, and check jot</summary>
	public readonly Span<D> Span => new(s, +j.on, +j.size);
	/// <inheritdoc cref="IArr{X, D, On}.Jot(Jot{X})"/>
	public readonly Arr<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.X<X>()));
	public readonly IRead<X, D, ON> AsOn<ON>() where ON : Const => new Arr<X, D, ON>(s, j);
	readonly ReadOnlySpan<D> IRead<X, D, On>.Span => Span;
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x <= +j.to; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<D>
	{
		protected Arr<X, D, On> s;
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerator<D> GetEnumerator()
		{
			for (int x = +s.j.on; x <= +s.j.to; x++) yield return s.s[x]; // s.j.via may change
		}
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerable<(D d, X x)> Each()
		{
			int x = +s.j.on; X o = s.on + -x;
			for (; x <= +s.j.to; x++) yield return (s.s[x], o + x); // s.j.via may change
		}
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot;
	/// return typed index if found, or throw exception</summary>
	public readonly X BinFind(D v)
		=> Span.BinarySearch(v, Comparer<D>.Default) is var x && x >= 0
			? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// return if found and typed index, or non-negative typed index to insert before</summary>
	public readonly bool BinFind(D v, out X x)
		=> Span.BinarySearch(v, Comparer<D>.Default) is var y && y >= 0
			? true._(x = on + y) : false._(x = on + ~y);
}

/// <summary>array jot for fixed length tails at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Buf<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual rolling array 0 based in fixed length, [index & Length-1]</summary>
	readonly D[] s;
	/// <summary>jot of self, <see cref="On.I"/> based, vs <see cref="Arr{X, T, On}.j"/></summary>
	Jot<X> j;

	/// <summary><see cref="On.I"/> based</summary>
	public readonly X on => j.on;
	public readonly X to => j.to;
	public readonly X via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => j;
	public readonly X bufSize => default(X) + (s?.Length ?? 0);

	public readonly ref D this[X x] => ref s[j.At(+x - +j.on) & s.Length - 1];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref D head => ref s[j.any ? +j.on & s.Length - 1 : throw new ArithmeticException()];
	public readonly ref D tail => ref s[j.any ? +j.to & s.Length - 1 : throw new ArithmeticException()];
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I) & s.Length - 1];

	public static int BufSize(int z) => 1 << (32 - int.LeadingZeroCount(z - 1)); // 1<<32==1 for z<=1
	/// <summary>new array with tail size, jot is empty</summary>
	public Buf(X size) { s = +size > 0 ? new D[BufSize(+size)] : []; j = On.J<X>(); }
	/// <summary>new array with an actual one, jot is empty</summary>
	public Buf(D[] s) { if (s.Length != BufSize(s.Length)) throw new(); this.s = s; j = On.J<X>(); }
	/// <summary>new array with tail size and jot</summary>
	public Buf(X size, Jot<X> j) : this(+size > 0 ? new D[BufSize(+size)] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	Buf(D[] s, Jot<X> j) { if (+j.size > s.Length) throw new(); this.s = s; this.j = j; }

	/// <summary>add a data after tail; on may changes for fixed length tails; implicit 'ref this'</summary>
	public Buf<X, D, On> Ad(D d)
	{
		s[+(j.to += 1) & s.Length - 1] = d;
		if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	IArr<X, D, On> IArr<X, D, On>.Ad(D d) => Ad(d);
	public Buf<X, D, On> More(X z)
	{
		_ = checked((uint)+z);
		j.to += +z; if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	public Buf<X, D, On> Less(X z)
	{
		_ = checked((uint)+z);
		X v = j.via + -+z; _ = checked((uint)unchecked(+v - On.I));
		j = (j.on.Min(v), .., v); return this;
	}
	/// <summary>drop all data, zero jot; implicit 'ref this'</summary>
	public Buf<X, D, On> Clear()
	{
		Array.Clear(s); j = On.J<X>(); return this;
	}

	readonly bool split(out (int o1, int z1, int o2, int z2) x)
	{
		if (nil) return true._(x = default);
		int o = +j.on & s.Length - 1, t = +j.to & s.Length - 1;
		if (o <= t) return true._(x = (o, t - o + 1, 0, 0));
		return false._(x = (o, s.Length - o, 0, t + 1));
	}
	public readonly ReadOnlySpan<D> Span {
		get {
			if (split(out var x)) return new(s, x.o1, x.z1);
			Span<D> S = new D[+j.size];
			new Span<D>(s, x.o1, x.z1).CopyTo(S); new Span<D>(s, x.o2, x.z2).CopyTo(S[x.z1..]);
			return S;
		}
	}
	public readonly Buf<X, D, On> CopyTo(Span<D> S)
	{
		if (split(out var x)) new Span<D>(s, x.o1, x.z1).CopyTo(S);
		else { new Span<D>(s, x.o1, x.z1).CopyTo(S); new Span<D>(s, x.o2, x.z2).CopyTo(S[x.z1..]); }
		return this;
	}

	/// <inheritdoc cref="IArr{X, D, On}.Jot(Jot{X})"/>
	public readonly Buf<X, D, On> Jot(Jot<X> j)
		=> new(s, (Jot<X>)(j.any ? this.j : (On.X<X>(), this.j.to)).At(j - j.on));
	public readonly IRead<X, D, ON> AsOn<ON>() where ON : Const
		=> new Buf<X, D, ON>(s, j + (ON.X<X>() + -On.I));
	readonly ReadOnlySpan<D> IRead<X, D, On>.Span => Span;
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s[x & s.Length - 1];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		for (X x = j.on; +x <= +j.to; x += 1) yield return (s[+x & s.Length - 1], x);
	}
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr{X, T, On}"/>;
/// X: typed index; On: which based</summary>
public abstract partial class List<X, D, On, S> : Arr<X, D, On>.Enum, IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
	where S : List<X, D, On, S>
{
	public X on => s.on;
	public X to => s.to;
	public X via => s.via;
	public bool any => s.any;
	public bool nil => s.nil;
	public X size => s.size;
	public Jot<X> jot => s.jot;

	public ref D this[X x] { get => ref s[x]; }
	/// <summary>read or write at head, ==[on]</summary>
	public ref D head => ref s.head;
	public ref D tail => ref s.tail;
	public ref D Tail(X x) => ref s.Tail(x);

	/// <summary>add a data after tail, resize the actual array if required</summary>
	public S Ad(D d) { s.Ad(d); return (S)this; } // not 'Add' to deny [..data] to call each Add
	IArr<X, D, On> IArr<X, D, On>.Ad(D d) => Ad(d);
	/// <summary>extend jot for more data after tail</summary>
	public S More(X z) { s.More(z); return (S)this; }
	/// <summary>shrink jot for less data before tail</summary>
	public S Less(X z) { s.Less(z); return (S)this; }
	/// <summary>drop a data, move data else</summary>
	public S Drop(X x) { s.Drop(x); return (S)this; }
	/// <summary>drop a jot of data, move data else</summary>
	public S Drop(Jot<X> j) { s.Drop(j); return (S)this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual S Clear() { s.Clear(); return (S)this; }

	/// <summary>0 based span of array jot for read and write, and check jot</summary>
	public Span<D> Span => s.Span;
	/// <inheritdoc cref="IArr{X, D, On}.Jot(Jot{X})"/>
	public abstract S Jot(Jot<X> j);
	public IRead<X, D, ON> AsOn<ON>() where ON : Const => s.AsOn<ON>();
	ReadOnlySpan<D> IRead<X, D, On>.Span => Span;
	IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);
}
/// <inheritdoc/>
public class List0<X, D> : List<X, D, X0, List0<X, D>>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>empty array</summary>
	public List0() => s = new(); // used by List s = []
	/// <summary>new array with an array</summary>
	public List0(Arr<X, D, X0> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List0(X size) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List0(IEnumerable<D> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List0(X size, Jot<X> j) => s = new(size, j);

	public override List0<X, D> Jot(Jot<X> j) => new(s.Jot(j));
}
/// <inheritdoc/>
public class List1<X, D> : List<X, D, X1, List1<X, D>>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>empty array</summary>
	public List1() => s = new(); // used by List s = []
	/// <summary>new array with an array</summary>
	public List1(Arr<X, D, X1> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List1(X size) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List1(IEnumerable<D> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List1(X size, Jot<X> j) => s = new(size, j);

	public override List1<X, D> Jot(Jot<X> j) => new(s.Jot(j));
}

public interface Const
{
	static abstract int I { get; }
	static abstract X X<X>() where X : IAdditionOperators<X, int, X>;
	static abstract Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>;
}
public struct X0 : Const
{
	public static int I => 0;
	public static X X<X>() where X : IAdditionOperators<X, int, X> => default;
	public static Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
		=> Jot<X>.Z;
}
public struct X1 : Const
{
	public static int I => 1;
	public static X X<X>() where X : IAdditionOperators<X, int, X> => default(X) + 1;
	public static Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
		=> Jot<X>.l;
}
