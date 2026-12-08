//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

public readonly partial struct EX<TE, TX>
	where TE : Enum where TX : IUnaryPlusOperators<TX, int>, IAdditionOperators<TX, int, TX>
{
	readonly int d;

	private EX(TE e) => d = (int)(ValueType)e;
	private EX(TX x) => d = +x;
	public static implicit operator EX<TE, TX>(TE e) => new(e);
	public static implicit operator EX<TE, TX>(TX x) => new(x);

	public bool E(out TE e) { var ok = d < 0; e = ok ? (TE)(object)d : default; return ok; }
	public bool X(out TX x) { var ok = d >= 0; x = ok ? default(TX) + d : default; return ok; }
	public bool Is(TE e) => d < 0 && d == (int)(ValueType)e;

	public static explicit operator TE(EX<TE, TX> ex) => (TE)(object)ex.d;
	public static explicit operator TX(EX<TE, TX> ex) => default(TX) + ex.d;
}

/// <summary>typed index, _ for name only, actual value is int</summary>
public readonly partial struct X<_> : IUnaryPlusOperators<X<_>, int>,
	IAdditionOperators<X<_>, int, X<_>>, ISubtractionOperators<X<_>, int, X<_>>,
	IComparisonOperators<X<_>, X<_>, bool>, IComparable<X<_>>
{
	readonly int x;
	/// <summary>!= -1</summary>
	public readonly bool yes => x != -1;
	/// <summary>== -1</summary>
	public readonly bool no => x == -1;
	/// <summary>0</summary>
	public static readonly X<_> Z = default;
	/// <summary>1</summary>
	public static readonly X<_> l = Z + 1;
	/// <summary>-1</summary>
	public static readonly X<_> No = Z - 1;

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
public interface IArr<X, T, On> : IJot<X>, IEnum<T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	ref T this[X x] { get; }
	/// <summary>read or write at tail, ==[to]</summary>
	ref T tail { get; }
	/// <summary>read or write on <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	ref T Tail(X x);

	IArr<X, T, On> _Add(T d);

	/// <summary>copy to 0 based span</summary>
	IArr<X, T, On> CopyTo(Span<T> s);
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	IArr<X, T, On> Jot(Jot<X> j);
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="IJot{X}.jot"/></summary>
	IArr<X, T, On> Jot(int on, X via);
}

/// <summary>array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, T, On> : IArr<X, T, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array <see cref="On.X"/> head but 0 based for debug, may large than jot</summary>
	T[] s;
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
	public readonly ref T this[X x] => ref s[j.At(+x - On.I)];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref T head => ref s[j.any ? +j.on : throw new ArithmeticException()];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref T tail => ref s[j.any ? +j.to : throw new ArithmeticException()];
	/// <summary>read or write on <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public readonly ref T Tail(X x) => ref s[j.AtBack(+x - On.I)];

	static readonly T[] empty = On.I == 0 ? [] : new T[On.I]; // for Span
	/// <summary>empty array</summary>
	public Arr() => s = empty; // used by Arr a = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new T[+size + On.I] : empty) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr(IEnumerable<T> s) : this(On.I == 0 ? [.. s] : On.I == 1 ? [default, .. s]
		: throw new NotSupportedException(typeof(On).Name))
	{ }
	/// <summary>new array with an actual one, jot is full</summary>
	public Arr(T[] s) { this.s = s; if (s.Length > On.I) j.via += s.Length - On.I; }
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new T[+size + On.I] : empty, j) { }
	/// <summary>array with an actual one and jot</summary>
	public Arr(T[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	internal Arr<X, T, On> _Add(T d)
	{
		_More(1); s[+j.to] = d;
		return this;
	}
	IArr<X, T, On> IArr<X, T, On>._Add(T d) => _Add(d);
	internal Arr<X, T, On> _More(int z)
	{
		if (z <= 0) return this;
		if (+(j.via += z) > s.Length)
			Array.Resize(ref s, Math.Max(+j.via, s.Length + s.Length >> 2) + 4095 & ~4095);
		return this;
	}
	internal Arr<X, T, On> _Less(int z)
	{
		if (z <= 0) return this;
		X v = j.via + -z; if (+v < +j.on) throw new ArithmeticException();
		j.via = v; return this;
	}
	internal Arr<X, T, On> _Drop(X x) => _Drop((x, x, ..));
	internal Arr<X, T, On> _Drop(Jot<X> j)
	{
		if (j.nil) return this;
		j = (Jot<X>)this.j.At(j - On.J<X>());
		Array.Copy(s, +j.via, s, +j.on, +this.j.via - +j.via);
		this.j.via += -+j.size;
		return this;
	}
	internal Arr<X, T, On> _Clear()
	{
		if (s.Length <= 1024) Array.Clear(s); else s = empty;
		j = On.J<X>(); return this;
	}

	/// <summary>0 based span of array jot, and check jot</summary>
	public readonly Span<T> Span => new(s, +j.on, +j.size);
	public readonly IArr<X, T, On> CopyTo(Span<T> s) { Span.CopyTo(s); return this; }
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Arr<X, T, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.J<X>()));
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Arr<X, T, On> Jot(int on, X via) => Jot((default(X) + on, via));
	readonly IArr<X, T, On> IArr<X, T, On>.Jot(Jot<X> j) => Jot(j);
	readonly IArr<X, T, On> IArr<X, T, On>.Jot(int on, X via) => Jot(on, via);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<T> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(T d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x < +j.via; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<T>
	{
		protected Arr<X, T, On> s;
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerator<T> GetEnumerator()
		{
			for (int x = +s.j.on; x < +s.j.via; x++) yield return s.s[x]; // s.j.via may change
		}
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerable<(T d, X x)> Each()
		{
			int x = +s.j.on; X o = s.on + -x;
			for (; x < +s.j.via; x++) yield return (s.s[x], o + x); // s.j.via may change
		}
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(T v) =>
		Span.BinarySearch(v, Comparer<T>.Default) is var x && x >= 0
		? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot.
	/// </summary>
	/// <returns>typed index if found, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(T v, out X x) =>
		Span.BinarySearch(v, Comparer<T>.Default) is var y && y >= 0
		? (x = on + y, ok: true).ok : (x = on + ~y, ok: false).ok;
}

/// <summary>array jot for fixed length tails at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Buf<X, T, On> : IArr<X, T, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual rolling array in fixed length, [index & Length-1]</summary>
	readonly T[] s;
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

	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly ref T this[X x] => ref s[j.At(+x - +j.on) & s.Length - 1];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref T head => ref s[j.any ? +j.on & s.Length - 1 : throw new ArithmeticException()];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref T tail => ref s[j.any ? +j.to & s.Length - 1 : throw new ArithmeticException()];
	/// <summary>read or write on <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public readonly ref T Tail(X x) => ref s[j.AtBack(+x - On.I) & s.Length - 1];

	/// <summary>new array with tail size, jot is empty</summary>
	public Buf(X size) : this(+size > 0 ? new T[+size] : []) { }
	/// <summary>new array with an actual one, jot is empty</summary>
	public Buf(T[] s) { _ = s[On.I]; this.s = s; }
	/// <summary>new array with tail size and jot</summary>
	public Buf(X size, Jot<X> j) : this(+size > 0 ? new T[+size] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	public Buf(T[] s, Jot<X> j)
	{
		_ = s[On.I]; this.s = s; this.j = j;
		if (+j.size > s.Length) throw new ArgumentException("jot size");
	}

	internal Buf<X, T, On> _Add(T d)
	{
		s[+j.via & s.Length - 1] = d; j.via += 1;
		if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	IArr<X, T, On> IArr<X, T, On>._Add(T d) => _Add(d);
	internal Buf<X, T, On> _More(int z)
	{
		if (z <= 0) return this;
		j.via = checked(j.via + z); if (+j.size - s.Length is int oz && oz > 0) j.on += oz;
		return this;
	}
	internal Buf<X, T, On> _Less(int z)
	{
		if (z <= 0) return this;
		X v = j.via + -z; if (+v < On.I) throw new ArithmeticException();
		j.via = v; if (+v < +j.on) j.on = v; return this;
	}
	internal Buf<X, T, On> _Clear()
	{
		Array.Clear(s); j = On.J<X>(); return this;
	}

	public readonly IArr<X, T, On> CopyTo(Span<T> S)
	{
		int o = +j.on & s.Length - 1, v = +j.via & s.Length - 1;
		if (o <= v) new Span<T>(s, o, v - o).CopyTo(S);
		else { new Span<T>(s, o, s.Length - o).CopyTo(S); new Span<T>(s, 0, v).CopyTo(S[(v - o)..]); }
		return this;
	}
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Buf<X, T, On> Jot(Jot<X> j) =>
		new(s, (Jot<X>)(j.any ? this.j : (On.X<X>(), this.j.via)).At(j - j.on));
	/// <summary>array with jot of <see cref="On.X"/> based <see cref="jot"/></summary>
	public readonly Buf<X, T, On> Jot(int on, X via) => Jot((default(X) + on, via));
	readonly IArr<X, T, On> IArr<X, T, On>.Jot(Jot<X> j) => Jot(j);
	readonly IArr<X, T, On> IArr<X, T, On>.Jot(int on, X via) => Jot(on, via);

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<T> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x & s.Length - 1];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(T d, X x)> Each()
	{
		for (X x = j.on; +x < +j.via; x += 1) yield return (s[+x & s.Length - 1], x);
	}
}

public static partial class Extension
{
	/// <summary>add a data after tail, resize the actual array if required; use 'ref this'</summary>
	public static Arr<X, T, On> Ad<X, T, On>(ref this Arr<X, T, On> s, T d) // not 'Add' to deny [..data] to call each Add
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Add(d);
	/// <summary>extend jot for more data after tail; use 'ref this'</summary>
	public static Arr<X, T, On> More<X, T, On>(ref this Arr<X, T, On> s, X z)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._More(+z);
	/// <summary>shrink jot for less data before tail; use 'ref this'</summary>
	public static Arr<X, T, On> Less<X, T, On>(ref this Arr<X, T, On> s, X z)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Less(+z);
	/// <summary>drop a data, move data else; use 'ref this'</summary>
	public static Arr<X, T, On> Drop<X, T, On>(ref this Arr<X, T, On> s, X x)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Drop(x);
	/// <summary>drop a jot of data, move data else; use 'ref this'</summary>
	public static Arr<X, T, On> Drop<X, T, On>(ref this Arr<X, T, On> s, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Drop(j);
	/// <summary>drop all data, zero jot; use 'ref this'</summary>
	public static Arr<X, T, On> Clear<X, T, On>(ref this Arr<X, T, On> s)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Clear();
	//BUG: C#14 'extension(ref)': a.Ad() ok, but b.a.Ad() fail; 'static (ref this)' above no bug
	//extension<X, T>(ref Arr<X, T, On> s)
	//	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : ConstOn
	//{
	//	public Arr<X, T, On> Ad(T d) => s = s._Add(d); // not 'Add' to deny [..data] to call each Add
	//	public Arr<X, T, On> More(X z) => s = s._More(+z);
	//	public Arr<X, T, On> Less(X z) => s = s._Less(+z);
	//	public Arr<X, T, On> Drop(X x) => s = s._Drop(x);
	//	public Arr<X, T, On> Drop(Jot<X> j) => s = s._Drop(j);
	//	public Arr<X, T, On> Clear() => s = s._Clear();
	//}

	/// <summary>add a data after tail, resize the actual array if required; use 'ref this'</summary>
	public static Buf<X, T, On> Ad<X, T, On>(ref this Buf<X, T, On> s, T d) // not 'Add' to deny [..data] to call each Add
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Add(d);
	/// <summary>drop all data, zero jot; use 'ref this'</summary>
	public static Buf<X, T, On> Clear<X, T, On>(ref this Buf<X, T, On> s)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Clear();
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr{X, T, On}"/>;
/// X: typed index; On: which based</summary>
public abstract partial class List<X, T, On, L> : Arr<X, T, On>.Enum, IArr<X, T, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
	where L : List<X, T, On, L>
{
	public X on => s.on;
	public X to => s.to;
	public X via => s.via;
	public bool any => s.any;
	public bool nil => s.nil;
	public X size => s.size;
	public Jot<X> jot => s.jot;

	/// <summary>read or write at typed index of <see cref="On.X"/> based <see cref="jot"/></summary>
	public ref T this[X x] { get => ref s[x]; }
	/// <summary>read or write at head, ==[on]</summary>
	public ref T head => ref s.head;
	/// <summary>read or write at tail, ==[to]</summary>
	public ref T tail => ref s.tail;
	/// <summary>read or write on <see cref="On.X"/> based backward typed index, ==[to-(x-On.X)]</summary>
	public ref T Tail(X x) => ref s.Tail(x);

	/// <summary>add a data after tail, resize the actual array if required</summary>
	public L Ad(T d) { s.Ad(d); return (L)this; } // not 'Add' to deny [..data] to call each Add
	IArr<X, T, On> IArr<X, T, On>._Add(T d) => Ad(d);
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
	public Span<T> Span => s.Span;
	public IArr<X, T, On> CopyTo(Span<T> s) { s.CopyTo(s); return this; }
	/// <summary>array with jot inside this array jot</summary>
	public abstract L Jot(Jot<X> j);
	/// <summary>array with jot inside this array jot</summary>
	public L Jot(int on, X via) => Jot((default(X) + on, via));
	IArr<X, T, On> IArr<X, T, On>.Jot(Jot<X> j) => Jot(j);
	IArr<X, T, On> IArr<X, T, On>.Jot(int on, X via) => Jot(on, via);
}
/// <inheritdoc/>
public class List<X, T> : List<X, T, X0, List<X, T>>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>empty array</summary>
	public List() => s = new();
	/// <summary>new array with an array</summary>
	public List(Arr<X, T, X0> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List(X size) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List(IEnumerable<T> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List(X size, Jot<X> j) => s = new(size, j);

	public override List<X, T> Jot(Jot<X> j) => new(s.Jot(j));
}
/// <inheritdoc/>
public class List1<X, T> : List<X, T, X1, List1<X, T>>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>empty array</summary>
	public List1() => s = new();
	/// <summary>new array with an array</summary>
	public List1(Arr<X, T, X1> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List1(X size) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List1(IEnumerable<T> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List1(X size, Jot<X> j) => s = new(size, j);

	public override List1<X, T> Jot(Jot<X> j) => new(s.Jot(j));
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

public interface IEnum<out T> : IEnumerable<T> where T : allows ref struct
{
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
