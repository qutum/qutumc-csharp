//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
global using Jot = qutum.parser.Jot<int>;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace qutum.parser;

/// <summary>typed index, _ for name only, actual value is int</summary>
public partial struct X<_> : IUnaryPlusOperators<X<_>, int>, IComparisonOperators<X<_>, X<_>, bool>,
	IAdditionOperators<X<_>, int, X<_>>, IBitwiseOperators<X<_>, X<_>, X<_>>, IComparable<X<_>>
{
	int x;
	/// <summary>== 0</summary>
	public readonly bool zero => x == 0;
	/// <summary>>= 0</summary>
	public readonly bool zpos => x >= 0;
	/// <summary>&lt;= 0</summary>
	public readonly bool zneg => x <= 0;
	/// <summary>> 0</summary>
	public readonly bool pos => x > 0;
	/// <summary>&lt; 0</summary>
	public readonly bool neg => x < 0;
	/// <summary>> 1</summary>
	public readonly bool pos1 => x > 1;
	/// <summary>&lt; -1</summary>
	public readonly bool neg1 => x < -1;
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

	/// <summary>int value to this index</summary>
	public static explicit operator X<_>(int x) => new() { x = x };
	/// <summary>int string</summary>
	public override readonly string ToString() => x.ToString();

	/// <summary>this index to int value</summary>
	public static int operator +(X<_> a) => a.x;
	public static bool operator ==(X<_> a, X<_> b) => a.x == b.x;
	public static bool operator !=(X<_> a, X<_> b) => a.x != b.x;
	public static bool operator <(X<_> a, X<_> b) => a.x < b.x;
	public static bool operator <=(X<_> a, X<_> b) => a.x <= b.x;
	public static bool operator >(X<_> a, X<_> b) => a.x > b.x;
	public static bool operator >=(X<_> a, X<_> b) => a.x >= b.x;
	public static X<_> operator +(X<_> a, X<_> b) => (X<_>)(a.x + b.x);
	public static X<_> operator -(X<_> a, X<_> b) => (X<_>)(a.x - b.x);
	public static X<_> operator +(X<_> a, int b) => (X<_>)(a.x + b);
	public static X<_> operator -(X<_> a, int b) => (X<_>)(a.x - b);
	public static X<_> operator ++(X<_> a) => a += 1;
	public static X<_> operator --(X<_> a) => a -= 1;
	public static X<_> operator |(X<_> a, X<_> b) => (X<_>)(a.x | b.x);
	public static X<_> operator &(X<_> a, X<_> b) => (X<_>)(a.x & b.x);
	public static X<_> operator ^(X<_> a, X<_> b) => (X<_>)(a.x ^ b.x);
	public static X<_> operator ~(X<_> a) => (X<_>)~a.x;
	public readonly int CompareTo(X<_> that) => x - that.x;
	public override readonly bool Equals(object obj) => obj is X<_> x && this.x == x.x;
	public override readonly int GetHashCode() => x;
}

/// <summary>jot of data, [On,To] inclusive end, [On,Via) exclusive end</summary>
/// <typeparam name="X">typed index (or int)</typeparam>
public interface IJot<out X> where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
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
	public readonly Range range => +_o..+_v;
	public readonly void Deconstruct(out X on, out X to, out X via) => (on, to, via) = (_o, this.to, _v);

	public static readonly Jot<X> Z = default;
	public static readonly Jot<X> l = Z + 1.X<X>();
	public static implicit operator Jot<X>((X on, X to, Range) j) => (j.on, checked(j.to + 1));
	public static implicit operator Jot<X>((X on, X via) j) => new() { _o = j.on, _v = j.via };
	public static explicit operator Jot<int>(Jot<X> j) => (+j._o, +j._v);
	public static Jot<X> operator +(Jot<X> a, Jot<X> b) => (a.on + +b.on, a.via + +b.via);
	public static Jot<X> operator -(Jot<X> a, Jot<X> b) => (a.on + -+b.on, a.via + -+b.via);
	public static Jot<X> operator +(Jot<X> a, X b) => (a.on + +b, a.via + +b);

	public readonly long At(int x, long to = -1)
	{
		long at = +on + (long)(uint)x, v = +via - at + to;
		_ = checked((ulong)v); return at;
	}
	public readonly long AtBack(int x, long to = -1)
	{
		long at = +via - (long)(uint)+x + to, o = at - +on;
		_ = checked((ulong)o); return at;
	}
	public readonly Jot<X> In(Jot<X> Out) => (((int)Out.At(+on, 0)).X<X>(), ((int)Out.At(+via, 0)).X<X>());

	/// <summary>enumerate a copy of this jot</summary>
	public readonly IEnumerator<X> GetEnumerator() { for (X x = on; +x < +via; x += 1) yield return x; }
}

/// <summary>array jot at typed index (or int); use 'ref this' to change the jot;
/// X: typed index; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, T, On> : IJot<X>, IEnum<T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array <see cref="On.X"/> head but 0 based for debug, may large than jot</summary>
	public T[] s;
	/// <summary>jot <see cref="On.X"/> based</summary>
	Jot<X> j = Jot<X>.Z + On.X.X<X>();

	/// <summary><see cref="On.X"/> based</summary>
	public readonly X on => On.X.X<X>();
	public readonly X to => j.size + (On.X - 1); // j.via - j.on - 1 + On.X
	public readonly X via => j.size + On.X; // j.via - j.on + On.X
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;

	/// <summary>read or write at typed index inside <see cref="j">jot</see></summary>
	public readonly ref T this[X x] => ref s[j.At(+x - On.X)];
	/// <summary>read or write at head, ==[on]</summary>
	public readonly ref T head => ref s[+j.on];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref T tail => ref s[+j.to];
	/// <summary>read or write on backward typed index, ==[to-(x-on)]</summary>
	public readonly ref T Tail(X x) => ref s[j.AtBack(+x - On.X)];

	/// <summary>empty array</summary>
	public Arr() => s = []; // used for Arr<X, T> a = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new T[+size + On.X] : []) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr(IEnumerable<T> s) : this
		(On.X == 0 ? [.. s] : On.X == 1 ? [default, .. s] : [.. Enumerable.Repeat(default(T), On.X), .. s])
	{ }
	/// <summary>new array with an actual one, jot is full</summary>
	public Arr(T[] s) { this.s = s; if (s.Length > On.X) j.via += s.Length - On.X; }
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new T[+size + On.X] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	public Arr(T[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	internal Arr<X, T, On> _Add(T d)
	{
		if (+j.via >= s.Length)
			Array.Resize(ref s, +j.via + (s.Length < 16384 ? int.Max(s.Length, 1023) : s.Length >> 1));
		s[+j.via] = d; j.via += 1;
		return this;
	}
	internal Arr<X, T, On> _More(int z)
	{
		X v = j.via + z; // TODO _ = checked((uint)(s.Length - +v));
		j.via = v; return this;
	}
	internal Arr<X, T, On> _Drop(X x) => _Drop((x, x, ..));
	internal Arr<X, T, On> _Drop(Jot<X> j)
	{
		if (j.nil) return this;
		j = (j - (on, on)).In(this.j);
		Array.Copy(s, +j.via, s, +j.on, +this.j.via - +j.via);
		this.j.via += -+j.size;
		return this;
	}
	internal Arr<X, T, On> _Resize(X size, bool keepJ = false)
		=> _Resize(size, keepJ ? j : (on, checked(size + On.X)));
	internal Arr<X, T, On> _Resize(X size, Jot<X> j)
	{
		Array.Resize(ref s, +size + On.X); this.j = j; _ = Span; return this;
	}
	internal Arr<X, T, On> _Clear()
	{
		if (s.Length <= 1024) Array.Clear(s); else s = [];
		j = Jot<X>.Z + on; return this;
	}

	/// <summary>0 based span of array jot, and check jot</summary>
	public readonly Span<T> Span => new(s, +j.on, +j.size);
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr<X, T, On> Jot(Jot<X> j) => new(s, (j - (on, on)).In(this.j));
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr<X, T, On> Jot(int on, X via) => Jot((on.X<X>(), via));

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<T> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(T d, X x)> Each()
	{
		int x = +j.on; X o = (On.X - x).X<X>();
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

	/// <summary>use <see cref="Array.BinarySearch{T}(T[], T)"/> to search a data in this array jot.
	/// </summary>
	/// <returns>typed index of BinarySearch returned, if not found and xNo is true: -1</returns>
	public readonly X BinFind(T v, bool neg1 = true) =>
		Span.BinarySearch(v, Comparer<T>.Default) is var x && x < 0 && neg1 ? (-1).X<X>() : on + x;
}
public static partial class Extension
{
	/// <summary>cast int to typed int</summary>
	public static X X<X>(this int x) where X : IAdditionOperators<X, int, X> => default(X) + x;

	/// <summary>add a data after tail, resize the actual array if required; use 'ref this'</summary>
	public static Arr<X, T, On> Ad<X, T, On>(ref this Arr<X, T, On> s, T d) // not 'Add' to deny [..data] to call each Add
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Add(d);
	/// <summary>extend jot for more data after tail; use 'ref this'</summary>
	public static Arr<X, T, On> More<X, T, On>(ref this Arr<X, T, On> s, int z)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._More(z);
	/// <summary>drop a data, move data else; use 'ref this'</summary>
	public static Arr<X, T, On> Drop<X, T, On>(ref this Arr<X, T, On> s, X x)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Drop(x);
	/// <summary>drop a jot of data, move data else; use 'ref this'</summary>
	public static Arr<X, T, On> Drop<X, T, On>(ref this Arr<X, T, On> s, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Drop(j);
	/// <summary>resize the actual array, unchange the jot or set it full; use 'ref this'</summary>
	public static Arr<X, T, On> Resize<X, T, On>(ref this Arr<X, T, On> s, X size, bool keepJ = false)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Resize(size, keepJ);
	/// <summary>resize the actual array, set jot; use 'ref this'</summary>
	public static Arr<X, T, On> Resize<X, T, On>(ref this Arr<X, T, On> s, X size, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Resize(size, j);
	/// <summary>drop all data, zero jot; use 'ref this'</summary>
	public static Arr<X, T, On> Clear<X, T, On>(ref this Arr<X, T, On> s)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
		=> s._Clear();
	//BUG: C#14 'extension(ref)': a.Ad() ok, but b.a.Ad() fail; 'static (ref this)' above no bug
	//extension<X, T>(ref Arr<X, T, On> s)
	//	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : ConstOn
	//{
	//	public Arr<X, T, On> Ad(T d) => s = s._Add(d); // not 'Add' to deny [..data] to call each Add
	//	public Arr<X, T, On> More(int z) => s = s._More(z);
	//	public Arr<X, T, On> Drop(X x) => s = s._Drop(x);
	//	public Arr<X, T, On> Drop(Jot<X> j) => s = s._Drop(j);
	//	public Arr<X, T, On> Resize(X size, bool keepJ = false) => s = s._Resize(size, keepJ);
	//	public Arr<X, T, On> Resize(X size, Jot<X> j) => s = s._Resize(size, j);
	//	public Arr<X, T, On> Clear() => s = s._Clear();
	//}
}

/// <summary>array jot at typed index (or int)</summary>
public interface IList<X, T> : IJot<X> where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>read or write at typed index inside jot</summary>
	ref T this[X x] { get; }
	/// <summary>read or write at tail, == Tail(0)</summary>
	ref T tail { get; }
	/// <summary>read or write on backward typed index, == [^x]</summary>
	ref T Tail(X x);

	/// <summary>add a data after tail, resize the actual array if required</summary>
	IList<X, T> Ad(T d); // not 'Add' to deny [..data] to call each Add
	/// <summary>drop all data, zero jot</summary>
	IList<X, T> Clear();

	/// <summary>array with jot inside this array jot</summary>
	IList<X, T> Jot(Jot<X> j);
	/// <summary>array with jot inside this array jot</summary>
	IList<X, T> Jot(int on, X via);
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr{X, T}"/></summary>
public partial class List<X, T> : Arr<X, T, X0>.Enum, IList<X, T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	public X on => s.on;
	public X to => s.to;
	public X via => s.via;
	public bool any => s.any;
	public bool nil => s.nil;
	public X size => s.size;

	/// <summary>read or write at typed index inside jot</summary>
	public ref T this[X x] { get => ref s[x]; }
	/// <summary>read or write at head, == [0]</summary>
	public ref T head => ref s.head;
	/// <summary>read or write at tail, == Tail(0)</summary>
	public ref T tail => ref s.tail;
	/// <summary>read or write on backward typed index, == [^x]</summary>
	public ref T Tail(X x) => ref s.Tail(x);

	/// <summary>new array with an array</summary>
	public List(Arr<X, T, X0> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List(X size = default) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List(IEnumerable<T> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List(X size, Jot<X> j) => s = new(size, j);
	/// <summary>add a data after tail, resize the actual array if required</summary>
	public List<X, T> Ad(T d) { s.Ad(d); return this; } // not 'Add' to deny [..data] to call each Add
	/// <summary>extend jot for more data after tail</summary>
	public List<X, T> More(int z) { s.More(z); return this; }
	/// <summary>drop a data, move data else</summary>
	public List<X, T> Drop(X x) { s.Drop(x); return this; }
	/// <summary>drop a jot of data, move data else</summary>
	public List<X, T> Drop(Jot<X> j) { s.Drop(j); return this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual List<X, T> Clear() { s.Clear(); return this; }

	/// <summary>Span of array jot</summary>
	public Span<T> Span => s.Span;
	/// <summary>array with jot inside this array jot</summary>
	public List<X, T> Jot(Jot<X> j) => new(s.Jot(j));
	/// <summary>array with jot inside this array jot</summary>
	public List<X, T> Jot(int on, X via) => new(s.Jot(on, via));

	IList<X, T> IList<X, T>.Ad(T d) => Ad(d);
	IList<X, T> IList<X, T>.Clear() => Clear();
	IList<X, T> IList<X, T>.Jot(Jot<X> j) => Jot(j);
	IList<X, T> IList<X, T>.Jot(int on, X via) => Jot(on, via);
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr1{X, T}"/></summary>
public partial class List1<X, T> : Arr<X, T, X1>.Enum, IList<X, T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	public X on => s.on;
	public X to => s.to;
	public X via => s.via;
	public bool any => s.any;
	public bool nil => s.nil;
	public X size => s.size;

	/// <summary>read or write at typed index inside jot</summary>
	public ref T this[X x] { get => ref s[x]; }
	/// <summary>read or write at head, == [1]</summary>
	public ref T head => ref s.head;
	/// <summary>read or write at tail, == Tail(1)</summary>
	public ref T tail => ref s.tail;
	/// <summary>read or write on backward typed index, == [^x]</summary>
	public ref T Tail(X x) => ref s.Tail(x);

	/// <summary>new array with an array</summary>
	public List1(Arr<X, T, X1> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List1(X size = default) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List1(IEnumerable<T> ds) => s = new(ds);
	/// <summary>new array with size and jot</summary>
	public List1(X size, Jot<X> j) => s = new(size, j);
	/// <summary>add a data after tail, resize the actual array if required</summary>
	public List1<X, T> Ad(T d) { s.Ad(d); return this; } // not 'Add' to deny [..data] to call each Add
	/// <summary>extend jot for more data after tail</summary>
	public List1<X, T> More(int z) { s.More(z); return this; }
	/// <summary>drop a data, move data else</summary>
	public List1<X, T> Drop(X x) { s.Drop(x); return this; }
	/// <summary>drop a jot of data, move data else</summary>
	public List1<X, T> Drop(Jot<X> j) { s.Drop(j); return this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual List1<X, T> Clear() { s.Clear(); return this; }

	/// <summary>0 based span of array jot</summary>
	public Span<T> Span => s.Span;
	/// <summary>array with jot inside this array jot</summary>
	public List1<X, T> Jot(Jot<X> j) => new(s.Jot(j));
	/// <summary>array with jot inside this array jot</summary>
	public List1<X, T> Jot(int on, X via) => new(s.Jot(on, via));

	IList<X, T> IList<X, T>.Ad(T d) => Ad(d);
	IList<X, T> IList<X, T>.Clear() => Clear();
	IList<X, T> IList<X, T>.Jot(Jot<X> j) => Jot(j);
	IList<X, T> IList<X, T>.Jot(int on, X via) => Jot(on, via);
}

/// <summary>like Span but 1 based</summary>
public readonly ref struct Span1<T> : IJot<int>
{
	/// <summary>actual span, 0 based 0 head</summary>
	readonly Span<T> s;
	public Span1(Span<T> s) => this.s = s;
	public Span1(T[] s, Jot j) => this.s = s.AsSpan(j.on, j.size);

	/// <summary>1 for 1 based</summary>
	public readonly int on => 1;
	public readonly int to => s.Length;
	public readonly int via => s.Length + 1;
	public readonly bool any => s.Length > 0;
	public readonly bool nil => s.Length <= 0;
	public readonly int size => s.Length;
	public ref T this[int x] => ref s[x - 1];
	public ref T this[Index x] => ref s[x.GetOffset(via) - 1];

	public Span<T> Span => s;
	public Span1<T> this[Jot j] => new(s.Slice(j.on - 1, j.size));
	public Span1<T> this[Range j] => this[(Jot)(j.Start.GetOffset(via), j.End.GetOffset(via))];
	public Span1<T> Slice(int x, int len) => new(s.Slice(x - 1, len));
	public void CopyTo(Span1<T> to) => s.CopyTo(to.s);
	public void CopyTo(Span<T> to) => s.CopyTo(to);
}

public interface Const
{
	static abstract int X { get; }
}
public struct X0 : Const
{
	public static int X => 0;
}
public struct X1 : Const
{
	public static int X => 1;
}

public interface IEnum<out T> : IEnumerable<T> where T : allows ref struct
{
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
