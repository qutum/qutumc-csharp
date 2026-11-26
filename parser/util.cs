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
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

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

public static partial class Extension
{
	/// <summary>cast int jot to typed jot</summary>
	public static Jot<X<_>> X<_>(this Jot j) => ((X<_>)j.on, (X<_>)j.via);

	public static X<_> Min<_>(this X<_> a, X<_> b) => a < b ? a : b;
	public static X<_> Max<_>(this X<_> a, X<_> b) => a < b ? b : a;
	/// <summary>increase by 1 if &lt; z, so max is z</summary><returns>increased &lt; z</returns>
	public static bool IncLess(this ref int d, int z) => d < z && ++d < z;
	/// <summary>increase by 1 if &lt; z, so max is z</summary><returns>increased &lt; z</returns>
	public static bool IncLess<_>(this ref X<_> d, int z) => +d < z && +(++d) < z;

	public static bool Adds<T>(this ISet<T> s, IEnumerable<T> add)
	{
		if (add == null) return false;
		var z = s.Count; s.UnionWith(add); return s.Count > z;
	}

	extension<T>(IEnumerable<T> s)
	{
		/// <summary>enumerate data, add each index by a shift</summary>
		public IEnumerable<(T d, int x)> Each(int shift = 0)
		{
			foreach (var d in s) yield return (d, shift++);
		}

		/// <summary>same as <see cref="Arr{X, T}.Arr(IEnumerable{T})"/>, _ for type inference only</summary>
		public Arr<X, T> ToArr<X>(X _ = default)
			where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> => new(s);

		public Dictionary<T, V> ToDict<V>(Func<T, V, V> value)
		{
			var kv = new Dictionary<T, V>();
			foreach (var d in s)
				kv[d] = kv.TryGetValue(d, out var v) ? value(d, v) : value(d, default);
			return kv;
		}
		public Dictionary<K, V> ToDict<K, V>(Func<T, K> key, Func<K, V, V> value)
		{
			var kv = new Dictionary<K, V>();
			foreach (var d in s) {
				var k = key(d);
				kv[k] = kv.TryGetValue(k, out var v) ? value(k, v) : value(k, default);
			}
			return kv;
		}
		public Dictionary<T, int> ToCount() => s.ToDict<T, int>((d, z) => z + 1);
	}

	extension<T>(IEnumerable<T> s) where T : struct
	{
		/// <summary>enumerate data, append null if data is empty</summary>
		public IEnumerable<T?> May()
		{
			bool no = true;
			foreach (var d in s) { no = false; yield return d; }
			if (no) yield return null;
		}
		/// <returns>head of checked data, or null</returns>
		public T? Head(Func<T, bool> If)
		{
			foreach (var d in s) if (If(d)) return d;
			return null;
		}
	}
}

/// <summary>tree node with four direction uncyclic links</summary>
public partial class Tree<T> : IEnum<T> where T : Tree<T>
{
	/// <summary>parent node; if null, this is root or one root of forest</summary>
	public T up;
	/// <summary>previous sibling node.
	/// if not null: prev.next == this, if null and up not null: up.head == this</summary>
	public T prev;
	/// <summary>next sibling node.
	/// if not null: next.prev == this, if null and up not null: up.tail == this</summary>
	public T next;
	/// <summary>head of sub nodes.
	/// if not null: head.up == this && head.prev == null && tail != null, if null: tail == null</summary>
	public T head;
	/// <summary>tail of sub nodes.
	/// if not null: tail.up == this && tail.next == null && head != null, if null: head == null</summary>
	public T tail;

	/// <returns>the most prev sibling; if up not null: == up.head</returns>
	public T First()
	{
		if (up != null)
			return up.head;
		var t = (T)this;
		while (t.prev != null)
			t = t.prev;
		return t;
	}
	/// <returns>the most next sibling; if up not null: == up.tail</returns>
	public T Last()
	{
		if (up != null)
			return up.tail;
		var t = (T)this;
		while (t.next != null)
			t = t.next;
		return t;
	}

	/// <summary>cut this from up and siblings, to be a single root
	/// </summary><returns>this</returns>
	public T Cut(bool keepLink = false)
	{
		if (prev == null)
			up?.head = next;
		if (next == null)
			up?.tail = prev;
		prev?.next = next;
		next?.prev = prev;
		if (!keepLink)
			up = prev = next = null;
		return (T)this;
	}

	/// <summary>append t and all siblings after this.Last; this must be root, t must be first root
	/// </summary><returns>this</returns>
	public T Append(T t)
	{
		if (t == null)
			return (T)this;
		Debug.Assert(up == null && t.up == null && t.prev == null);
		(t.prev = Last()).next = t;
		return (T)this;
	}
	/// <summary>cut all t subs from t, append them after this.Last; this must be root
	/// </summary><returns>this</returns>
	public T AppendSubOf(T t)
	{
		if (t?.head == null)
			return (T)this;
		Debug.Assert(up == null);
		var x = t.head;
		t.head = t.tail = null;
		(x.prev = Last()).next = x;
		for (x.up = null; x.next != null; x.up = null)
			x = x.next;
		return (T)this;
	}

	/// <summary>add t and all siblings after this.tail; t must be first root
	/// </summary><returns>this</returns>
	public T Add(T t)
	{
		if (t == null)
			return (T)this;
		Debug.Assert(t.up == null && t.prev == null);
		var end = t;
		for (end.up = (T)this; end.next != null; end.up = (T)this)
			end = end.next;
		if (head == null)
			head = t;
		else
			(t.prev = tail).next = t;
		tail = end;
		return (T)this;
	}
	/// <summary>add t and all siblings before this.head; t must be first root
	/// </summary><returns>this</returns>
	public T HeadAdd(T t)
	{
		if (t == null)
			return (T)this;
		Debug.Assert(t.up == null && t.prev == null);
		var end = t;
		for (end.up = (T)this; end.next != null; end.up = (T)this)
			end = end.next;
		if (tail == null)
			tail = end;
		else
			(end.next = head).prev = end;
		head = t;
		return (T)this;
	}
	/// <summary>cut all t subs from t, add them after this.tail
	/// </summary><returns>this</returns>
	public T AddSubOf(T t)
	{
		if (t?.head == null)
			return (T)this;
		var x = t.head;
		t.head = t.tail = null;
		x.up = null;
		return Add(x);
	}

	/// <summary>enumerate subs from head to tail</summary>
	public IEnumerator<T> GetEnumerator()
	{
		for (var x = head; x != null; x = x.next) yield return x;
	}

	/// <summary>enumerate subs backward from tail to head</summary>
	public IEnumerable<T> Backward()
	{
		for (var x = tail; x != null; x = x.prev) yield return x;
	}
}

public struct BitSet : IEnum<int>
{
	public ulong[] bits;
	public readonly bool Empty => size == 0;
	readonly int size => bits?.Length ?? 0;

	public BitSet Use(int max)
	{
		bits ??= new ulong[(max + 63) >> 6]; return this;
	}
	public readonly BitSet Or(int x)
	{
		bits[x >> 6] |= 1UL << (x & 63); return this;
	}
	public readonly bool Or(BitSet s)
	{
		if (bits == s.bits) return false;
		var more = false;
		for (int z = s.size, x = 0; x < z; x++)
			more |= bits[x] != (bits[x] |= s.bits[x]);
		return more;
	}
	public readonly BitSet Or(IEnumerable<int> s)
	{
		foreach (var x in s ?? [])
			Or(x);
		return this;
	}
	public readonly BitSet NewOr(BitSet s, bool may = false)
	{
		var p = bits; var q = s.bits; int y = size, z = s.size;
		if (may ? p == q || z == 0 : y == 0 && z == 0)
			return this;
		if (y > z)
			(p, q, y, z) = (q, p, z, y);
		BitSet copy = new() { bits = new ulong[z] };
		for (var x = 0; x < y; x++)
			copy.bits[x] = p[x] | q[x];
		for (var x = y; x < z; x++)
			copy.bits[x] = q[x];
		return copy;
	}
	public readonly bool Same(BitSet s)
	{
		if (bits == s.bits) return true;
		if (size != s.size) return false;
		for (var x = 0; x < bits.Length; x++)
			if (bits[x] != s.bits[x])
				return false;
		return true;
	}
	public static BitSet One(int max, int x) => new BitSet().Use(max).Or(x);

	public readonly int Min()
	{
		for (int x = 0, y = 0; x < bits.Length; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) return x << 6 | y;
		return int.MaxValue;
	}
	public readonly int Max()
	{
		for (int x = size - 1, y = 63; x >= 0; x--, y = 63)
			for (ulong b = bits[x]; b != 0; b <<= 1, y--)
				if ((long)b < 0) return x << 6 | y;
		return int.MinValue;
	}
	public readonly IEnumerator<int> GetEnumerator()
	{
		for (int x = 0, y = 0; x < size; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) yield return x << 6 | y;
	}
}

// meaningless _ is for distinguish only
public struct BitSet<_> : IEnum<X<_>>
{
	public BitSet set;
	public readonly bool Empty => set.Empty;

	public BitSet<_> Use(X<_> max) { set.Use(+max); return this; }
	public readonly BitSet<_> Or(X<_> x) { set.Or(+x); return this; }
	public readonly bool Or(BitSet<_> s) => set.Or(s.set);
	public readonly BitSet<_> Or(IEnumerable<X<_>> s)
	{
		foreach (var x in s ?? []) set.Or(+x); return this;
	}
	public readonly BitSet<_> NewOr(BitSet<_> s, bool may = false)
	{
		var set = this.set.NewOr(s.set, may);
		return set.bits == this.set.bits ? this : new() { set = set };
	}
	public readonly bool Same(BitSet<_> s) => set.Same(s.set);
	public static BitSet<_> One(X<_> max, X<_> x) => new BitSet<_>().Use(max).Or(x);

	public readonly X<_> Min() => (X<_>)set.Min();
	public readonly X<_> Max() => (X<_>)set.Max();
	public readonly IEnumerator<X<_>> GetEnumerator()
	{
		foreach (int x in set) yield return (X<_>)x;
	}
}

public interface IEnum<out T> : IEnumerable<T> where T : allows ref struct
{
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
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

public readonly struct StrMake
{
	internal readonly StringBuilder s;

	public StrMake() => s = new();
	public StrMake(out StrMake s) : this() => s = this;
	public static implicit operator StrMake(string s) => new StrMake() + s;
	public static implicit operator string(StrMake s) => s.ToString();

	public static StrMake operator +(StrMake s, object d)
	{
		if (d is not StrMake m) s.s.Append(d);
		else if (m.s != s.s) s.s.Append(m.s);
		return s;
	}
	public static StrMake operator -(StrMake s, object d) => s.s.Length > 0 ? s + d : s;
	public StrMake F(string format, params object[] args)
	{
		s.AppendFormat(format, args); return this;
	}

	public int Size => s.Length;
	public override string ToString() => s.ToString();
}

public class EnvWriter : IndWriter, IDisposable
{
	protected EnvWriter() : base(null) { }

	static readonly EnvWriter env = new();
	bool pressKey;

	public static EnvWriter Use(bool pressKey)
	{
		env.pressKey = pressKey;
		return Use();
	}
	public new static EnvWriter Use()
	{
		if (env.output == null) {
			Console.OutputEncoding = new UTF8Encoding(false, false);
			env.output = Console.Out;
			Console.SetOut(env);
		}
		return (EnvWriter)((IndWriter)env).Use();
	}

	protected override void Dispose(bool _)
	{
		if (output != null && indents.Count == 0) {
			Console.SetOut(output);
			output = null;
			try {
				if (pressKey && !Console.IsInputRedirected
						&& GetConsoleProcessList(procs, 1) == 1) {
					Write("Press Any Key ... "); Flush();
					Console.ReadKey(true);
				}
			}
			catch (DllNotFoundException) { }
		}
		base.Dispose(true);
	}

	public new static EnvWriter Indent(string ind = "\t", string ind2 = null)
		=> (EnvWriter)((IndWriter)env).Indent(ind, ind2);

	protected override void Print(ReadOnlyMemory<char>? s)
	{
		base.Print(s);
		if (Debugger.IsAttached) Debug.Write(s);
	}
	protected override void Print() { base.Print(); if (Debugger.IsAttached) Debug.Flush(); }

	[System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0079:Remove unnecessary suppression")]
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "SYSLIB1054")]
	[DllImport("kernel32.dll", SetLastError = false)]
	static extern uint GetConsoleProcessList(uint[] procs, uint n);
	static readonly uint[] procs = new uint[1];
}

public class IndWriter(TextWriter output) : StringWriter, IDisposable
{
	protected TextWriter output = output;
	protected readonly List<(string ind, string ind2)> indents = [];
	protected bool lineStart = true;

	public IndWriter Use() => Indent("");
	public IndWriter Indent(string ind = "\t", string ind2 = null)
	{
		indents.Add((ind ?? throw new ArgumentNullException(nameof(ind)), ind2));
		return this;
	}

	protected override void Dispose(bool _)
	{
		if (indents.Count > 0)
			indents.RemoveAt(indents.Count - 1);
	}

	public override void Flush()
	{
		base.Flush();
		foreach (var cs in GetStringBuilder().GetChunks()) {
			int x = 0, z = 0;
			while (z >= 0 && x < cs.Length) {
				z = cs.Span[x..].IndexOfAny('\n', '\r');
				if (z != 0) {
					if (lineStart) {
						for (var y = 0; y < indents.Count; y++)
							if (indents[y].ind?.Length > 0)
								Print(indents[y].ind.AsMemory());
						for (var y = 0; y < indents.Count; y++)
							if (indents[y].ind2 != null)
								indents[y] = (indents[y].ind2, null);
					}
					lineStart = false;
					Print(z < 0 ? cs[x..] : cs.Slice(x, z));
				}
				lineStart = z >= 0 && cs.Span[x + z] == '\n';
				if (lineStart)
					Print(cs.Slice(x + z, 1));
				x += z + 1;
			}
		}
		Print();
		GetStringBuilder().Clear();
	}

	protected virtual void Print(ReadOnlyMemory<char>? s) => output.Write(s);
	protected virtual void Print() => output.Flush();

	public override void WriteLine() { base.WriteLine(); Flush(); }

	public override void WriteLine(bool value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(char value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(char[] buffer) { base.WriteLine(buffer); Flush(); }

	public override void WriteLine(char[] buffer, int index, int size)
	{
		base.WriteLine(buffer, index, size); Flush();
	}

	public override void WriteLine(decimal value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(double value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(int value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(long value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(object value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(float value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(string value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(string format, object arg0)
	{
		base.WriteLine(format, arg0); Flush();
	}

	public override void WriteLine(string format, object arg0, object arg1)
	{
		base.WriteLine(format, arg0, arg1); Flush();
	}

	public override void WriteLine(string format, object arg0, object arg1, object arg2)
	{
		base.WriteLine(format, arg0, arg1, arg2); Flush();
	}

	public override void WriteLine(string format, params object[] arg)
	{
		base.WriteLine(format, arg); Flush();
	}

	public override void WriteLine(uint value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(ulong value) { base.WriteLine(value); Flush(); }

	public override void WriteLine(ReadOnlySpan<char> buffer) { base.WriteLine(buffer); Flush(); }

	public override void WriteLine(StringBuilder value) { base.WriteLine(value); Flush(); }
}
