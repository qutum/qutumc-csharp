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

/// <summary>jot of data, [on,to] inclusive end, [on,via) exclusive end, default size should be 0</summary>
/// <typeparam name="X">typed index (or int)</typeparam>
public partial struct Jot<X> : IJot<X>, IEnum<X>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>index on head, [_o]==head</summary>
	X _o;
	/// <summary>exclusive index via tail, tail==[_v-1]</summary>
	X _v; // should not be int.MinValue since to==_v-1 overflow

	public X on { readonly get => _o; set => _o = value; }
	public X to { readonly get => _v + -1; set => _v = checked(value + 1); }
	public X via { readonly get => _v; set => _v = value; }
	public readonly bool any => +_o < +_v;
	public readonly bool nil => +_o >= +_v;
	public readonly X size => _v + -+_o;
	public readonly Jot<X> jot => this;
	public readonly Range range => +_o..+_v;
	public readonly void Deconstruct(out X on, out X to, out X via) => (on, to, via) = (_o, this.to, _v);

	public static readonly Jot<X> Z = default;
	public static readonly Jot<X> l = X1.J<X>();
	public static implicit operator Jot<X>((X on, X to, Range) j) => (j.on, checked(j.to + 1));
	public static implicit operator Jot<X>((X on, X via) j) => new() { _o = j.on, _v = j.via };
	public static explicit operator Jot<int>(Jot<X> j) => (+j._o, +j._v);
	public static explicit operator Jot<X>(Jot<int> j) => (Z._o + j._o, Z._v + j._v);
	public static Jot<X> operator +(Jot<X> a, Jot<X> b) => (a.on + +b.on, a.via + +b.via);
	public static Jot<X> operator -(Jot<X> a, Jot<X> b) => (a.on + -+b.on, a.via + -+b.via);
	public static Jot<X> operator +(Jot<X> a, X b) => (a.on + +b, a.via + +b);
	public static Jot<X> operator -(Jot<X> a, X b) => (a.on + -+b, a.via + -+b);

	/// <summary>0 based</summary>
	public readonly int At(int x, long to = -1)
	{
		long at = +on + (long)(uint)x; if (at > +via + to) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>0 based backward</summary>
	public readonly int AtBack(int x, long to = -1)
	{
		long at = +via + to - (long)(uint)+x;
		if (at < +on) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>0 based</summary>
	public readonly Jot At(Jot<X> In) => (At(+In.on, 0), At(+In.via, 0));

	/// <summary>enumerate a copy of this jot</summary>
	public readonly IEnumerator<X> GetEnumerator() { for (X x = on; +x < +via; x += 1) yield return x; }
}

/// <summary>array jot at typed index (or int); X: typed index; On: which based</summary>
public interface IArr<X, D, On> : IJot<X>, IEnum<D>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>read at typed index of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	D this[X x] { get; }
	/// <summary>read at tail, ==[to]</summary>
	D tail { get; }
	/// <summary>read at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	D Tail(X x);

	/// <summary>copy to 0 based span</summary>
	IArr<X, D, On> CopyTo(Span<D> s);
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	IArr<X, D, On> Jot(Jot<X> j);
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	IArr<X, D, On> Jot(int on, X via);
}
public interface IArrAd<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	new ref D this[X x] { get; }
	/// <summary>read or write at tail, ==[to]</summary>
	new ref D tail { get; }
	/// <summary>read or write at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	new ref D Tail(X x);
	D IArr<X, D, On>.this[X x] => this[x];
	D IArr<X, D, On>.tail => tail;
	D IArr<X, D, On>.Tail(X x) => Tail(x);

	IArrAd<X, D, On> Ad(D d);
	/// <inheritdoc cref="IArr{X, T, On}.Jot(Jot{X})"/>

	new IArrAd<X, D, On> Jot(Jot<X> j);
	/// <inheritdoc cref="IArr{X, T, On}.Jot(int,X)"/>
	new IArrAd<X, D, On> Jot(int on, X via);
	IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);
	IArr<X, D, On> IArr<X, D, On>.Jot(int on, X via) => Jot(on, via);
}

/// <summary>read array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Read<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array <see cref="On.X"/> head but 0 based for debug, may large than jot</summary>
	ReadOnlyMemory<D> s;
	/// <summary>jot of <see cref="s"/>, <see cref="On.X"/> head</summary>
	Jot<X> j = On.J<X>();

	/// <summary><see cref="On.X"/> based</summary>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.X
	public readonly X via => j.size + On.I; // j.via - j.on + On.X
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, via);

	/// <summary>read at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly D this[X x] => s.Span[j.At(+x - On.I)];
	/// <summary>read at head, ==[on]</summary>
	public readonly D head => s.Span[j.any ? +j.on : throw new ArithmeticException()];
	/// <summary>read at tail, ==[to]</summary>
	public readonly D tail => s.Span[j.any ? +j.to : throw new ArithmeticException()];
	/// <summary>read at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public readonly D Tail(X x) => s.Span[j.AtBack(+x - On.I)];

	static readonly ReadOnlyMemory<D> empty = On.I == 0 ? [] : new D[On.I]; // for Span
	/// <summary>empty array</summary>
	public Read() => s = empty; // used by Read s = []
	/// <summary>new array with size, jot is full</summary>
	public Read(X size) : this(+size > 0 ? new D[+size + On.I] : empty) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Read(IEnumerable<D> s) : this((On.I == 0 ? s : On.I == 1 ? s.Prepend(default)
		: throw new NotSupportedException(typeof(On).Name)).ToArray().AsMemory())
	{ }
	/// <summary>new array with an actual one, jot is full</summary>
	public Read(ReadOnlyMemory<D> s) { this.s = s; if (s.Length > On.I) j.via += s.Length - On.I; }
	/// <summary>new array with size and jot</summary>
	public Read(X size, Jot<X> j) : this(+size > 0 ? new D[+size + On.I] : empty, j) { }
	/// <summary>array with an actual one and jot</summary>
	public Read(ReadOnlyMemory<D> s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	/// <summary>0 based span of array jot, and check jot</summary>
	public readonly ReadOnlySpan<D> Span => s.Span.Slice(+j.on, +j.size);
	public readonly IArr<X, D, On> CopyTo(Span<D> s) { Span.CopyTo(s); return this; }
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Read<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.J<X>()));
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Read<X, D, On> Jot(int on, X via) => Jot((default(X) + on, via));
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(int on, X via) => Jot(on, via);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s.Span[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x < +j.via; x++) yield return (s.Span[x], o + x);
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(D v) =>
		Span.BinarySearch(v, Comparer<D>.Default) is var x && x >= 0
		? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(D v, out X x) =>
		Span.BinarySearch(v, Comparer<D>.Default) is var y && y >= 0
		? (x = on + y, ok: true).ok : (x = on + ~y, ok: false).ok;
}

/// <summary>array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, D, On> : IArrAd<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array <see cref="On.X"/> head but 0 based for debug, may large than jot</summary>
	D[] s;
	/// <summary>jot of <see cref="s"/>, <see cref="On.X"/> head</summary>
	Jot<X> j = On.J<X>();

	/// <summary><see cref="On.X"/> based</summary>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.X
	public readonly X via => j.size + On.I; // j.via - j.on + On.X
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, via);

	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly ref D this[X x] => ref s[j.At(+x - On.I)];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref D head => ref s[j.any ? +j.on : throw new ArithmeticException()];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref D tail => ref s[j.any ? +j.to : throw new ArithmeticException()];
	/// <summary>read or write at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I)];

	static readonly D[] empty = On.I == 0 ? [] : new D[On.I]; // for Span
	/// <summary>empty array</summary>
	public Arr() => s = empty; // used by Arr s = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new D[+size + On.I] : empty) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr(IEnumerable<D> s) : this(On.I == 0 ? [.. s] : On.I == 1 ? [default, .. s]
		: throw new NotSupportedException(typeof(On).Name))
	{ }
	/// <summary>new array with an actual one, jot is full</summary>
	public Arr(D[] s) { this.s = s; if (s.Length > On.I) j.via += s.Length - On.I; }
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new D[+size + On.I] : empty, j) { }
	/// <summary>array with an actual one and jot</summary>
	public Arr(D[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	/// <summary>add a data after tail, resize the actual array if required; implicit 'ref this'</summary>
	public Arr<X, D, On> Ad(D d)
	{
		More(default(X) + 1); s[+j.to] = d;
		return this;
	}
	IArrAd<X, D, On> IArrAd<X, D, On>.Ad(D d) => Ad(d);
	/// <summary>extend jot for more data after tail; implicit 'ref this'</summary>
	public Arr<X, D, On> More(X z)
	{
		if (+z <= 0) return this;
		if (+(j.via += +z) > s.Length)
			Array.Resize(ref s, Math.Max(+j.via, s.Length + s.Length >> 2) + 4095 & ~4095);
		return this;
	}
	/// <summary>shrink jot for less data before tail; implicit 'ref this'</summary>
	public Arr<X, D, On> Less(X z)
	{
		if (+z <= 0) return this;
		X v = j.via + -+z; if (+v < +j.on) throw new ArithmeticException();
		j.via = v; return this;
	}
	/// <summary>drop a data, move data else; implicit 'ref this'</summary>
	public Arr<X, D, On> Drop(X x) => Drop((x, x, ..));
	/// <summary>drop jot of data, move data else; implicit 'ref this'</summary>
	public Arr<X, D, On> Drop(Jot<X> j)
	{
		if (j.nil) return this;
		j = (Jot<X>)this.j.At(j - On.J<X>());
		Array.Copy(s, +j.via, s, +j.on, +this.j.via - +j.via);
		this.j.via += -+j.size;
		return this;
	}
	/// <summary>drop all data, zero jot; implicit 'ref this'</summary>
	public Arr<X, D, On> Clear()
	{
		if (s.Length <= 1024) Array.Clear(s); else s = empty;
		j = On.J<X>(); return this;
	}

	/// <summary>0 based span of array jot, and check jot</summary>
	public readonly Span<D> Span => new(s, +j.on, +j.size);
	public readonly IArr<X, D, On> CopyTo(Span<D> s) { Span.CopyTo(s); return this; }
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Arr<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.J<X>()));
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Arr<X, D, On> Jot(int on, X via) => Jot((default(X) + on, via));
	readonly IArrAd<X, D, On> IArrAd<X, D, On>.Jot(Jot<X> j) => Jot(j);
	readonly IArrAd<X, D, On> IArrAd<X, D, On>.Jot(int on, X via) => Jot(on, via);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x < +j.via; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<D>
	{
		protected Arr<X, D, On> s;
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerator<D> GetEnumerator()
		{
			for (int x = +s.j.on; x < +s.j.via; x++) yield return s.s[x]; // s.j.via may change
		}
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerable<(D d, X x)> Each()
		{
			int x = +s.j.on; X o = s.on + -x;
			for (; x < +s.j.via; x++) yield return (s.s[x], o + x); // s.j.via may change
		}
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(D v) =>
		Span.BinarySearch(v, Comparer<D>.Default) is var x && x >= 0
		? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(D v, out X x) =>
		Span.BinarySearch(v, Comparer<D>.Default) is var y && y >= 0
		? (x = on + y, ok: true).ok : (x = on + ~y, ok: false).ok;
}

/// <summary>array jot for fixed length tails at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Buf<X, D, On> : IArrAd<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual rolling array in fixed length, [index & Length-1]</summary>
	readonly D[] s;
	/// <summary>jot of self, <see cref="On.X"/> based, vs <see cref="Arr{X, T, On}.j"/></summary>
	Jot<X> j = On.J<X>();

	/// <summary><see cref="On.X"/> based</summary>
	public readonly X on => j.on;
	public readonly X to => j.to;
	public readonly X via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;
	public readonly Jot<X> jot => j;
	public readonly X bufSize => default(X) + s.Length;

	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly ref D this[X x] => ref s[j.At(+x - +j.on) & s.Length - 1];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref D head => ref s[j.any ? +j.on & s.Length - 1 : throw new ArithmeticException()];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref D tail => ref s[j.any ? +j.to & s.Length - 1 : throw new ArithmeticException()];
	/// <summary>read or write at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I) & s.Length - 1];

	/// <summary>new array with tail size, jot is empty</summary>
	public Buf(X size) : this(+size > 0 ? new D[+size] : []) { }
	/// <summary>new array with an actual one, jot is empty</summary>
	public Buf(D[] s) { _ = s[On.I]; this.s = s; }
	/// <summary>new array with tail size and jot</summary>
	public Buf(X size, Jot<X> j) : this(+size > 0 ? new D[+size] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	public Buf(D[] s, Jot<X> j)
	{
		_ = s[On.I]; this.s = s; this.j = j;
		if (+j.size > s.Length) throw new ArgumentException("jot size");
	}

	/// <summary>add a data after tail; on may changes for fixed length tails; implicit 'ref this'</summary>
	public Buf<X, D, On> Ad(D d)
	{
		s[+j.via & s.Length - 1] = d; j.via += 1;
		if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	IArrAd<X, D, On> IArrAd<X, D, On>.Ad(D d) => Ad(d);
	public Buf<X, D, On> More(X z)
	{
		if (+z <= 0) return this;
		j.via = checked(j.via + +z); if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	public Buf<X, D, On> Less(X z)
	{
		if (+z <= 0) return this;
		X v = j.via + -+z; if (+v < On.I) throw new ArithmeticException();
		j.via = v; if (+v < +j.on) j.on = v; return this;
	}
	/// <summary>drop all data, zero jot; implicit 'ref this'</summary>
	public Buf<X, D, On> Clear()
	{
		Array.Clear(s); j = On.J<X>(); return this;
	}

	public readonly IArr<X, D, On> CopyTo(Span<D> S)
	{
		int o = +j.on & s.Length - 1, v = +j.via & s.Length - 1;
		if (o <= v) new Span<D>(s, o, v - o).CopyTo(S);
		else { new Span<D>(s, o, s.Length - o).CopyTo(S); new Span<D>(s, 0, v).CopyTo(S[(v - o)..]); }
		return this;
	}
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Buf<X, D, On> Jot(Jot<X> j) =>
		new(s, (Jot<X>)(j.any ? this.j : (On.X<X>(), this.j.via)).At(j - j.on));
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Buf<X, D, On> Jot(int on, X via) => Jot((default(X) + on, via));
	readonly IArrAd<X, D, On> IArrAd<X, D, On>.Jot(Jot<X> j) => Jot(j);
	readonly IArrAd<X, D, On> IArrAd<X, D, On>.Jot(int on, X via) => Jot(on, via);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x & s.Length - 1];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		for (X x = j.on; +x < +j.via; x += 1) yield return (s[+x & s.Length - 1], x);
	}
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr{X, T, On}"/>;
/// X: typed index; On: which based</summary>
public abstract partial class List<X, D, On, L> : Arr<X, D, On>.Enum, IArrAd<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
	where L : List<X, D, On, L>
{
	public X on => s.on;
	public X to => s.to;
	public X via => s.via;
	public bool any => s.any;
	public bool nil => s.nil;
	public X size => s.size;
	public Jot<X> jot => s.jot;

	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public ref D this[X x] { get => ref s[x]; }
	/// <summary>read or write at head, ==[on]</summary>
	public ref D head => ref s.head;
	/// <summary>read or write at tail, ==[to]</summary>
	public ref D tail => ref s.tail;
	/// <summary>read or write at <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public ref D Tail(X x) => ref s.Tail(x);

	/// <summary>add a data after tail, resize the actual array if required</summary>
	public L Ad(D d) { s.Ad(d); return (L)this; } // not 'Add' to deny [..data] to call each Add
	IArrAd<X, D, On> IArrAd<X, D, On>.Ad(D d) => Ad(d);
	/// <summary>extend jot for more data after tail</summary>
	public L More(X z) { s.More(z); return (L)this; }
	/// <summary>shrink jot for less data before tail</summary>
	public L Less(X z) { s.Less(z); return (L)this; }
	/// <summary>drop a data, move data else</summary>
	public L Drop(X x) { s.Drop(x); return (L)this; }
	/// <summary>drop a jot of data, move data else</summary>
	public L Drop(Jot<X> j) { s.Drop(j); return (L)this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual L Clear() { s.Clear(); return (L)this; }

	/// <summary>Span of array jot</summary>
	public Span<D> Span => s.Span;
	public IArr<X, D, On> CopyTo(Span<D> s) { s.CopyTo(s); return this; }
	/// <summary>array with jot inside this array jot</summary>
	public abstract L Jot(Jot<X> j);
	/// <summary>array with jot inside this array jot</summary>
	public L Jot(int on, X via) => Jot((default(X) + on, via));
	IArrAd<X, D, On> IArrAd<X, D, On>.Jot(Jot<X> j) => Jot(j);
	IArrAd<X, D, On> IArrAd<X, D, On>.Jot(int on, X via) => Jot(on, via);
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
		=> default;
}
public struct X1 : Const
{
	public static int I => 1;
	public static X X<X>() where X : IAdditionOperators<X, int, X> => default(X) + 1;
	public static Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
		=> Jot<X>.Z + X<X>();
}
