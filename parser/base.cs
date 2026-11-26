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
	public static readonly X<_> l = (X<_>)1;
	/// <summary>-1</summary>
	public static readonly X<_> No = (X<_>)(-1);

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
/// <summary>jot of data, [On,To] inclusive end, [On,Via) exclusive end, default size should be 0</summary>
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

	public static readonly Jot<X> l = (default(X) + 1, default(X) + 1);
	public static implicit operator Jot<X>((X on, X to, Range) j) => (j.on, checked(j.to + 1));
	public static implicit operator Jot<X>((X on, X via) j) => new() { _o = j.on, _v = j.via };
	public static explicit operator Jot<int>(Jot<X> j) => (+j._o, +j._v);
	public static Jot<X> operator +(Jot<X> a, Jot<X> b) => (a.on + +b.on, a.via + +b.via);
	public static Jot<X> operator -(Jot<X> a, Jot<X> b) => (a.on + -+b.on, a.via + -+b.via);
	public static Jot<X> operator +(Jot<X> a, X b) => (a.on + +b, a.via + +b);

	/// <summary>enumerate a copy of this jot</summary>
	public readonly IEnumerator<X> GetEnumerator() { for (X x = on; +x < +via; x += 1) yield return x; }
}

/// <summary>array jot at typed index (or int); use 'ref this' to change the jot</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, T> : IJot<X>, IEnum<T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>actual array, may large than <see cref="j">jot</see></summary>
	public T[] s;
	/// <summary>jot</summary>
	Jot<X> j;

	/// <summary>0 for 0 based</summary>
	public readonly X on => default;
	public readonly X to => j.size + -1;
	public readonly X via => j.size;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;

	/// <summary>read or write at typed index inside <see cref="j">jot</see></summary>
	public readonly ref T this[X x] { get => ref Span[+x]; }
	/// <summary>read or write at head, ==[0]</summary>
	public readonly ref T head => ref Span[0];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref T tail => ref Span[^1];
	/// <summary>read or write on backward typed index 0 based, ==[to-x]</summary>
	public readonly ref T Tail(X x) => ref Span[^(+x + 1)];

	/// <summary>empty array</summary>
	public Arr() => s = []; // used for Arr<X, T> a = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new T[+size] : []) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr(IEnumerable<T> s) : this([.. s]) { }
	/// <summary>new array with an actual one, jot is full</summary>
	public Arr(T[] s) { this.s = s; j.via += s.Length; }
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new T[+size] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	public Arr(T[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	internal Arr<X, T> _Add(T d)
	{
		if (+j.via >= s.Length)
			Array.Resize(ref s, +j.via + (s.Length < 16384 ? int.Max(s.Length, 1024) : s.Length >> 1));
		s[+j.via] = d; j.via += 1;
		return this;
	}
	internal Arr<X, T> _More(int z)
	{
		X v = j.via + z; // TODO _ = checked((uint)(s.Length - +v));
		j.via = v; return this;
	}
	internal Arr<X, T> _Drop(X x) => _Drop((x, x, ..));
	internal Arr<X, T> _Drop(Jot<X> jj)
	{
		if (jj.nil) return this;
		_ = Span[jj.range]; jj += j.on;
			Array.Copy(s, +jj.via, s, +jj.on, +j.via - +jj.via);
		j.via += -+jj.size;
		return this;
	}
	internal Arr<X, T> _Resize(X size, bool keepJ = false) => _Resize(size, keepJ ? j : (default, size));
	internal Arr<X, T> _Resize(X size, Jot<X> j)
	{
		Array.Resize(ref s, +size); this.j = j; _ = Span; return this;
	}
	internal Arr<X, T> _Clear()
	{
		if (s.Length <= 1024) Array.Clear(s); else s = [];
		j = default; return this;
	}

	/// <summary>Span of array jot</summary>
	public readonly Span<T> Span => new(s, +j.on, +j.size);
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr<X, T> Jot(Jot<X> j)
	{
		_ = Span[j.range]; return new(s, j + this.j.on);
	}
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr<X, T> Jot(int on, X via) => Jot((default(X) + on, via));

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<T> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(T d, X x)> Each()
	{
		int x = +j.on; X o = default(X) + -x;
		for (; x < +j.via; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<T>
	{
		protected Arr<X, T> s;
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerator<T> GetEnumerator()
		{
			for (int x = +s.j.on; x < +s.j.via; x++) yield return s.s[x]; // s.j.via may change
		}
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerable<(T d, X x)> Each()
		{
			int x = +s.j.on; X o = default(X) + -x;
			for (; x < +s.j.via; x++) yield return (s.s[x], o + x); // s.j.via may change
		}
	}

	/// <summary>use <see cref="Array.BinarySearch{T}(T[], T)"/> to search a data in this array jot.
	/// </summary>
	/// <returns>typed index of BinarySearch returned, if not found and xNo is true: -1</returns>
	public readonly X BinFind(T v, bool xNo = true) =>
		default(X) + (Array.BinarySearch(s, +j.on, +j.size, v) is var x && x < 0 && xNo ? -1 : x);
}

/// <summary>array jot at typed index (or int) 1 based; use 'ref this' to change the jot</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr1<X, T> : IJot<X>, IEnum<T>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>actual array 0 based 1 head, may large than <see cref="j">jot</see></summary>
	public T[] s;
	/// <summary>jot 1 based</summary>
	public Jot<X> j = Jot<X>.l;

	/// <summary>1 for 1 based</summary>
	public readonly X on => default(X) + 1;
	public readonly X to => j.size;
	public readonly X via => j.size + 1;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly X size => j.size;

	/// <summary>read or write at typed index inside <see cref="j">jot</see></summary>
	public readonly ref T this[X x] { get => ref Span[+x]; }
	/// <summary>read or write at head, ==[1]</summary>
	public readonly ref T head => ref Span[1];
	/// <summary>read or write at tail, ==[to]</summary>
	public readonly ref T tail => ref Span[^1];
	/// <summary>read or write on backward typed index 1 based, ==[via-x]</summary>
	public readonly ref T Tail(X x) => ref Span[^+x];

	/// <summary>empty array</summary>
	public Arr1() => s = []; // used for Arr<X, T> a = []
	/// <summary>new array with size, jot is full</summary>
	public Arr1(X size) : this(+size > 0 ? new T[+size + 1] : []) { }
	/// <summary>new array of data, like [..s], jot is full</summary>
	public Arr1(IEnumerable<T> s) : this([default, .. s]) { }
	/// <summary>new array with an actual one 0 based, jot is full</summary>
	public Arr1(T[] s) { this.s = s; if (s.Length > 0) j.via += s.Length - 1; }
	/// <summary>new array with size and jot</summary>
	public Arr1(X size, Jot<X> j) : this(+size > 0 ? new T[+size + 1] : [], j) { }
	/// <summary>array with an actual one and jot</summary>
	public Arr1(T[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	internal Arr1<X, T> _Add(T d)
	{
		if (+j.via >= s.Length)
			Array.Resize(ref s, +j.via + (s.Length < 16384 ? int.Max(s.Length, 1023) : s.Length >> 1));
		s[+j.via] = d; j.via += 1;
		return this;
	}
	internal Arr1<X, T> _More(int z)
	{
		X v = j.via + z; _ = checked((uint)(s.Length - +v)); j.via = v;
		return this;
	}
	internal Arr1<X, T> _Drop(X x) => _Drop((x, x, ..));
	internal Arr1<X, T> _Drop(Jot<X> jj)
	{
		if (jj.nil) return this;
		_ = Span[jj.range]; jj += j.on + -1;
			Array.Copy(s, +jj.via, s, +jj.on, +j.via - +jj.via);
		j.via += -+jj.size;
		return this;
	}
	internal Arr1<X, T> _Resize(X size, bool keepJ = false) =>
		_Resize(size, keepJ ? j : Jot<X>.l + (default, size));
	internal Arr1<X, T> _Resize(X size, Jot<X> j)
	{
		Array.Resize(ref s, +size + 1); this.j = j; _ = Span; return this;
	}
	internal Arr1<X, T> _Clear()
	{
		if (s.Length <= 1024) Array.Clear(s); else s = [];
		j = Jot<X>.l; return this;
	}

	/// <summary>1 based span of array jot</summary>
	public readonly Span1<T> Span => new(s, (Jot)j);
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr1<X, T> Jot(Jot<X> j)
	{
		_ = Span[(Jot)j]; return new(s, j - Jot<X>.l + this.j.on);
	}
	/// <summary>array with jot inside this array jot</summary>
	public readonly Arr1<X, T> Jot(int on, X via) => Jot((default(X) + on, via));

	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerator<T> GetEnumerator()
	{
		for (int x = +j.on; x < +j.via; x++) yield return s[x];
	}
	/// <summary>enumerate this array of a jot copy</summary>
	public readonly IEnumerable<(T d, X x)> Each()
	{
		int x = +j.on; X o = default(X) + (1 - x);
		for (; x < +j.via; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<T>
	{
		protected Arr1<X, T> s;
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerator<T> GetEnumerator()
		{
			for (int x = +s.j.on; x < +s.j.via; x++) yield return s.s[x]; // s.j.via may change
		}
		/// <summary>enumerate this array, jot to/via may change</summary>
		public IEnumerable<(T d, X x)> Each()
		{
			int x = +s.j.on; X o = default(X) + (1 - x);
			for (; x < +s.j.via; x++) yield return (s.s[x], o + x); // s.j.via may change
		}
	}

	/// <summary>use <see cref="Array.BinarySearch{T}(T[], T)"/> to search a data in this array jot.
	/// </summary>
	/// <returns>typed index of BinarySearch returned, if not found and xNo is true: -1</returns>
	public readonly X BinFind(T v, bool xNo = true) =>
		default(X) + (Array.BinarySearch(s, +j.on, +j.size, v) is var x && x < 0 && xNo ? -1 : x);
}
public static class ArrExtension
{
	/// <summary>add a data after tail, resize the actual array if required; use 'ref this'</summary>
	public static Arr<X, T> Ad<X, T>(ref this Arr<X, T> s, T d) // not 'Add' to deny [..data] to call each Add
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Add(d);
	/// <summary>extend jot for more data after tail; use 'ref this'</summary>
	public static Arr<X, T> More<X, T>(ref this Arr<X, T> s, int z)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._More(z);
	/// <summary>drop a data, move data else; use 'ref this'</summary>
	public static Arr<X, T> Drop<X, T>(ref this Arr<X, T> s, X x)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Drop(x);
	/// <summary>drop a jot of data, move data else; use 'ref this'</summary>
	public static Arr<X, T> Drop<X, T>(ref this Arr<X, T> s, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Drop(j);
	/// <summary>resize the actual array, unchange the jot or set it full; use 'ref this'</summary>
	public static Arr<X, T> Resize<X, T>(ref this Arr<X, T> s, X size, bool keepJ = false)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Resize(size, keepJ);
	/// <summary>resize the actual array, set jot; use 'ref this'</summary>
	public static Arr<X, T> Resize<X, T>(ref this Arr<X, T> s, X size, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Resize(size, j);
	/// <summary>drop all data, zero jot; use 'ref this'</summary>
	public static Arr<X, T> Clear<X, T>(ref this Arr<X, T> s)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Clear();
	/// <summary>add a data after tail, resize the actual array if required; use 'ref this'</summary>
	public static Arr1<X, T> Ad<X, T>(ref this Arr1<X, T> s, T d) // not 'Add' to deny [..data] to call each Add
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Add(d);
	/// <summary>extend jot for more data after tail; use 'ref this'</summary>
	public static Arr1<X, T> More<X, T>(ref this Arr1<X, T> s, int z)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._More(z);
	/// <summary>drop a data, move data else; use 'ref this'</summary>
	public static Arr1<X, T> Drop<X, T>(ref this Arr1<X, T> s, X x)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Drop(x);
	/// <summary>drop a jot of data, move data else; use 'ref this'</summary>
	public static Arr1<X, T> Drop<X, T>(ref this Arr1<X, T> s, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Drop(j);
	/// <summary>resize the actual array, unchange the jot or set it full; use 'ref this'</summary>
	public static Arr1<X, T> Resize<X, T>(ref this Arr1<X, T> s, X size, bool keepJ = false)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Resize(size, keepJ);
	/// <summary>resize the actual array, set jot; use 'ref this'</summary>
	public static Arr1<X, T> Resize<X, T>(ref this Arr1<X, T> s, X size, Jot<X> j)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Resize(size, j);
	/// <summary>drop all data, zero jot; use 'ref this'</summary>
	public static Arr1<X, T> Clear<X, T>(ref this Arr1<X, T> s)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => s._Clear();
	//BUG: C#14 'extension(ref)': a.Ad() ok, but b.a.Ad() fail; 'static (ref this)' above no bug
	//extension<X, T>(ref Arr<X, T> s) where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
	//{
	//	public Arr<X, T> Ad(T d) => s = s._Add(d); // not 'Add' to deny [..data] to call each Add
	//	public Arr<X, T> More(int z) => s = s._More(z);
	//	public Arr<X, T> Drop(X x) => s = s._Drop(x);
	//	public Arr<X, T> Drop(Jot<X> j) => s = s._Drop(j);
	//	public Arr<X, T> Resize(X size, bool keepJ = false) => s = s._Resize(size, keepJ);
	//	public Arr<X, T> Resize(X size, Jot<X> j) => s = s._Resize(size, j);
	//	public Arr<X, T> Clear() => s = s._Clear();
	//}
	//extension<X, T>(ref Arr1<X, T> s) where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
	//{
	//	public Arr1<X, T> Ad(T d) => s = s._Add(d); // not 'Add' to deny [..data] to call each Add
	//	public Arr1<X, T> More(int z) => s = s._More(z);
	//	public Arr1<X, T> Drop(X x) => s = s._Drop(x);
	//	public Arr1<X, T> Drop(Jot<X> j) => s = s._Drop(j);
	//	public Arr1<X, T> Resize(X size, bool keepJ = false) => s = s._Resize(size, keepJ);
	//	public Arr1<X, T> Resize(X size, Jot<X> j) => s = s._Resize(size, j);
	//	public Arr1<X, T> Clear() => s = s._Clear();
	//}
}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr{X, T}"/></summary>
public partial class List<X, T> : Arr<X, T>.Enum, IJot<X>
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
	public List(Arr<X, T> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List(X size = default) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List(IEnumerable<T> ds) => s = new(ds);
	/// <summary>add a data after tail, resize the actual array if required</summary>
	public List<X, T> Ad(T d) { s.Ad(d); return this; } // not 'Add' to deny [..data] to call each Add
	/// <summary>drop a data, move data else</summary>
	public List<X, T> Drop(X x) { s.Drop(x); return this; }
	/// <summary>drop a jot of data, move data else</summary>
	public List<X, T> Drop(Jot<X> j) { s.Drop(j); return this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual List<X, T> Clear() { s.Clear(); return this; }
	}

/// <summary>array jot at typed index (or int); no need 'ref this' vs <see cref="Arr1{X, T}"/></summary>
public partial class List1<X, T> : Arr1<X, T>.Enum, IJot<X>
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
	/// <summary>read or write at tail, == [^1]</summary>
	public ref T tail => ref s.tail;
	/// <summary>read or write on backward typed index, == [^x]</summary>
	public ref T Tail(X x) => ref s.Tail(x);

	/// <summary>new array with an array</summary>
	public List1(Arr1<X, T> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List1(X size = default) => s = new(size);
	/// <summary>new array of data, like [..s], jot is full</summary>
	public List1(IEnumerable<T> ds) => s = new(ds);
	/// <summary>add a data after tail, resize the actual array if required</summary>
	public List1<X, T> Ad(T d) { s.Ad(d); return this; } // not 'Add' to deny [..data] to call each Add
	/// <summary>drop a data, move data else</summary>
	public List1<X, T> Drop(X x) { s.Drop(x); return this; }
	/// <summary>drop a jot of data, move data else</summary>
	public List1<X, T> Drop(Jot<X> j) { s.Drop(j); return this; }
	/// <summary>drop all data, zero jot</summary>
	public virtual List1<X, T> Clear() { s.Clear(); return this; }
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

public interface IEnum<out T> : IEnumerable<T> where T : allows ref struct
{
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
