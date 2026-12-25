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
	/// <returns>!= 0</returns>
	public readonly bool yes => x != 0;
	/// <returns>== 0</returns>
	public readonly bool no => x == 0;
	/// <summary>0</summary>
	public static readonly X<_> Z = default;
	/// <summary>1</summary>
	public static readonly X<_> l = Z + 1;
	/// <summary>-1</summary>
	public static readonly X<_> _l = Z - 1;

	/// <summary>cast int index to this index</summary>
	public X(int x) => this.x = x;
	/// <summary>cast int index to this index</summary>
	public static explicit operator X<_>(int x) => new(x);
	/// <summary>int string</summary>
	public override readonly string ToString() => x.ToString();

	/// <summary>cast this index to int index</summary>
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
	public override readonly int GetHashCode() => HashCode.Combine(x);
}

/// <summary>jot of data, [on,to] inclusive end, [on,via) exclusive end;
/// X: typed index or int</summary>
public interface IJot<X> where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <returns>index on head, [on]==head</returns>
	X on { get; }
	/// <returns>inclusive index to tail, tail==[to], to==via-1</returns>
	X to { get; }
	/// <returns>exclusive index via tail, tail==[via-1], via==to+1</returns>
	X via { get; }
	/// <returns>not empty, on &lt;= to, on &lt; via, also size > 0 if no overflow</returns>
	bool any { get; }
	/// <returns>empty, on > to, on >= via, also size &lt;= 0 if no overflow</returns>
	bool nil { get; }
	/// <returns>to-on+1, via-on (==via if on==0, ==to if on==1), should not overflow</returns>
	X size { get; }

	/// <returns>self jot [on,to]</returns>
	Jot<X> jot { get; }
}
/// <summary>jot of data, [on,to] inclusive end, [on,via) exclusive end; no overflow;
/// default size is 0 or 1; X: typed index or int</summary>
public partial struct Jot<X> : IJot<X>, IEnum<X>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	X o;
	/// <summary>is not int.MaxValue since via=to+1 overflow, default size 1</summary>
	X t;
	/// <summary>check no overflow and <see cref="size"/> >= 0</summary>
	static X T(X o, X t) { (checked(+t + 1) - +o).zpos(); return t; }
	/// <summary>check no underflow and <see cref="size"/> >= 0</summary>
	static X V(X o, X v) { var t = checked(v + -1); (+v - +o).zpos(); return t; }

	public X on { readonly get => o; set => o = value; }
	public X to { readonly get => t; set => t = T(o, value); }
	public X via { readonly get => t + 1; set => t = V(o, value); }
	public readonly bool any => +o <= +t;
	public readonly bool nil => +o > +t;
	/// <summary>no overflow</summary><inheritdoc/>
	public readonly X size => t + (1 - +o);
	public readonly Jot<X> jot => this;
	/// <summary>on..via</summary>
	public readonly Range range => +o..(+t + 1);
	public readonly void Deconstruct(out X on, out X to, out X via) => (on, to, via) = (o, t, t + 1);

	/// <summary>[0,-1] [0,0) size 0</summary>
	public static readonly Jot<X> Z = new() { o = default, t = default(X) + -1 };
	/// <summary>[1,0] [1,1) size 0</summary>
	public static readonly Jot<X> l = new() { o = default(X) + 1, t = default };

	/// <summary>given (on,to), check and make jot</summary>
	public static implicit operator Jot<X>((X on, X to) j) => new() { o = j.on, t = T(j.on, j.to) };
	/// <summary>given (on, .., via), check and make jot</summary>
	public static implicit operator Jot<X>((X on, Range, X via) j) => new() { o = j.on, t = V(j.on, j.via) };
	/// <summary>given (on, ^size), check and make jot [on,on+size), size >= 0</summary>
	public static implicit operator Jot<X>((X on, Index size) j) => (j.on, .., j.on + j.size.Value);
	public static explicit operator Jot<int>(Jot<X> j) => new() { o = +j.o, t = +j.t };
	public static explicit operator Jot<X>(Jot<int> j) => new() { o = Z.o + j.o, t = Z.o + j.t };
	/// <summary>check and make jot [on+x, to+x]</summary>
	public static Jot<X> operator +(Jot<X> a, X x) => (checked(a.o + +x), a.t + +x);
	/// <summary>check and make jot [on-x, to-x]</summary>
	public static Jot<X> operator -(Jot<X> a, X x) => (checked(a.o + -+x), a.t + -+x);
	/// <summary>check and make jot [on, to+more]</summary>
	public static Jot<X> operator *(Jot<X> a, X more) { a.to += more.zpos(); return a; }
	/// <summary>check and make jot [on, to-less]</summary>
	public static Jot<X> operator /(Jot<X> a, X less) { a.to += -less.zpos(); return a; }

	/// <summary>check 0 based x inside [on,to]</summary><returns>+on + x</returns>
	public readonly int At(int x)
	{
		long at = +o + (long)(uint)x; if (at > +t) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>check 0 based x backward inside [on,to]</summary><returns>+to - x</returns>
	public readonly int AtBack(int x)
	{
		long at = +t - (long)(uint)+x; if (at < +o) throw new ArithmeticException();
		return (int)at;
	}
	/// <summary>check 0 based j inside [on,via], make jot [+on+j.on,+on+j.to]</summary>
	public readonly Jot At(Jot<X> j)
	{
		Jot<X> v = new() { o = o, t = t + 1 }; return new() { o = v.At(+j.o), t = v.At(+j.t + 1) - 1 };
	}

	/// <summary>enumerate a copy of this jot</summary>
	public readonly IEnumerator<X> GetEnumerator() { for (X x = o; +x <= +t; x += 1) yield return x; }
}

/// <summary>read array jot at typed index; X: typed index or int; On: which based</summary>
public interface IRead<X, D, On> : IJot<X>, IEnum<D>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <returns>On.I based self jot [on,to]</returns>
	new Jot<X> jot { get; }

	/// <summary>read at typed index inside <see cref="jot"/></summary>
	D this[X x] { get; }
	/// <summary>read head, this[on]</summary>
	D head { get; }
	/// <summary>read tail, this[to]</summary>
	D tail { get; }
	/// <summary>read at On.I based backward typed index, this[to-(x-On.I)]</summary>
	D Tail(X x);

	/// <returns>0 based span of array jot for read, and check jot</returns>
	ReadOnlySpan<D> Span { get; }
	/// <summary>make array with On.I based j inside <see cref="jot"/> for read</summary>
	IRead<X, D, On> Jot(Jot<X> j);
	/// <summary>make array with ON.I (vs On.I) based <see cref="jot"/> for read,
	/// same size and data</summary>
	IRead<X, D, ON> As<ON>() where ON : Const;
}
/// <summary>read write array jot at typed index; X: typed index or int; On: which based</summary>
public interface IArr<X, D, On> : IRead<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>read write at typed index inside <see cref="jot"/></summary>
	new ref D this[X x] { get; }
	/// <summary>read write head, this[on]</summary>
	new ref D head { get; }
	/// <summary>read write tail, this[to]</summary>
	new ref D tail { get; }
	/// <summary>read write at On.I based backward typed index, this[to-(x-On.I)]</summary>
	new ref D Tail(X x);
	D IRead<X, D, On>.this[X x] => this[x];
	D IRead<X, D, On>.head => head;
	D IRead<X, D, On>.tail => tail;
	D IRead<X, D, On>.Tail(X x) => Tail(x);

	/// <summary>add a data after tail, resize the actual array if required</summary>
	void Ad(D d); // not 'Add' to deny [..data] to call each Add
	/// <summary>make array with On.I based j inside <see cref="IRead{X,D,On}.jot"/> for read write</summary>
	new IArr<X, D, On> Jot(Jot<X> j);
	IRead<X, D, On> IRead<X, D, On>.Jot(Jot<X> j) => Jot(j);
}

/// <summary>read array jot at typed index; use 'ref this' to change the jot;
/// X: typed index or int; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Read<X, D, On> : IRead<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array 0 head 0 based, may large than jot</summary>
	readonly ReadOnlyMemory<D> s;
	/// <summary>jot of <see cref="s"/>, 0 head 0 based</summary>
	Jot<X> j;

	/// <summary>== On.I based</summary><inheritdoc/>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.I
	public readonly X via => j.size + On.I; // j.via - j.on + On.I
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	/// <summary>no overflow</summary><inheritdoc/>
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, to);

	public readonly D this[X x] => s.Span[j.At(+x - On.I)];
	public readonly D head => s.Span[j.any ? +j.on : throw new ArithmeticException()];
	public readonly D tail => s.Span[j.any ? +j.to : throw new ArithmeticException()];
	public readonly D Tail(X x) => s.Span[j.AtBack(+x - On.I)];

	/// <summary>empty array for Span to check length if On.I > 0</summary>
	static readonly ReadOnlyMemory<D> empty = On.I == 0 ? [] : new D[On.I];
	/// <summary>empty array</summary>
	public Read() { s = empty; j = Jot<X>.Z; } // used by Read s = []
	/// <summary>new array of the actual array, jot is full</summary>
	public Read(ReadOnlyMemory<D> s) { this.s = s; j = (default(X), ^s.Length); }
	/// <summary>new array of the actual array, jot is full</summary>
	public Read(D[] s) : this(s.AsMemory()) { }
	/// <summary>array with jot of the actual array</summary>
	Read(ReadOnlyMemory<D> s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	public readonly ReadOnlySpan<D> Span => s.Span.Slice(+j.on, +j.size);
	/// <inheritdoc cref="IRead{X,D,On}.Jot(Jot{X})"/>
	public readonly Read<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.X<X>()));
	public readonly IRead<X, D, ON> As<ON>() where ON : Const => new Read<X, D, ON>(s, j);
	readonly IRead<X, D, On> IRead<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s.Span[x];
	}
	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x <= +j.to; x++) yield return (s.Span[x], o + x);
	}

	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot</summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(D d)
		=> Span.BinarySearch(d, Comparer<D>.Default) is var x && x >= 0
			? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot</summary>
	/// <returns>typed index if found, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(D d, out X x)
		=> Span.BinarySearch(d, Comparer<D>.Default) is var y && y >= 0
			? true._(x = on + y) : false._(x = on + ~y);
}

/// <summary>read write array jot at typed index; use 'ref this' to change the jot;
/// X: typed index or int; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Arr<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual array may large than jot, 0 based On.I default head for debug</summary>
	D[] s;
	/// <summary>jot of <see cref="s"/>, On.I head 0 based</summary>
	Jot<X> j;

	/// <summary>== On.I based</summary><inheritdoc/>
	public readonly X on => On.X<X>();
	public readonly X to => j.size + (On.I - 1); // j.via - j.on - 1 + On.I
	public readonly X via => j.size + On.I; // j.via - j.on + On.I
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	/// <summary>no overflow</summary><inheritdoc/>
	public readonly X size => j.size;
	public readonly Jot<X> jot => (on, to);

	public readonly ref D this[X x] => ref s[j.At(+x - On.I)];
	public readonly ref D head => ref s[j.any ? +j.on : throw new ArithmeticException()];
	public readonly ref D tail => ref s[j.any ? +j.to : throw new ArithmeticException()];
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I)];

	/// <summary>empty array for Span to check length if On.I > 0</summary>
	static readonly D[] empty = On.I == 0 ? [] : new D[On.I]; // for Span
	/// <summary>empty array</summary>
	public Arr() { s = empty; j = On.J<X>(); } // used by Arr s = []
	/// <summary>new array with size, jot is full</summary>
	public Arr(X size) : this(+size > 0 ? new D[+size + On.I] : empty) { }
	/// <summary>new array of the data, like [..s], jot is full</summary>
	public Arr(IEnumerable<D> s) : this(On.I == 0 ? [.. s] : On.I == 1 ? [default, .. s]
		: throw new NotSupportedException(typeof(On).Name))
	{ }
	/// <summary>new array of the actual array, jot is full</summary>
	public Arr(D[] s) { this.s = s; j = (On.X<X>(), ^(s.Length - On.I)); } // deny len < On.I
	/// <summary>new array with size and jot</summary>
	public Arr(X size, Jot<X> j) : this(+size > 0 ? new D[+size + On.I] : empty, j) { }
	/// <summary>new array with jot of the actual array</summary>
	Arr(D[] s, Jot<X> j) { this.s = s; this.j = j; _ = Span; }

	/// <summary>add a data after tail, resize the actual array if required</summary>
	/// <remarks>implicit 'ref this'</remarks>
	public void Ad(D d) { More(default(X) + 1); s[+j.to] = d; }
	/// <summary>extend jot for more data after tail</summary><remarks>implicit 'ref this'</remarks>
	public void More(X z)
	{
		if (+(j *= z).via > s.Length)
			Array.Resize(ref s, Math.Max(+j.via, s.Length + s.Length >> 2) + 4095 & ~4095);
	}
	/// <summary>shrink jot for less data before tail</summary><remarks>implicit 'ref this'</remarks>
	public void Less(X z) => j /= z;
	/// <summary>drop a data, move following data toward head</summary><remarks>implicit 'ref this'</remarks>
	public void Drop(X x) => Drop((x, x));
	/// <summary>drop jot of data, move following data toward head</summary>
	/// <remarks>implicit 'ref this'</remarks>
	public void Drop(Jot<X> j)
	{
		if (j.nil) return;
		j = (Jot<X>)this.j.At(j - On.X<X>());
		Array.Copy(s, +j.via, s, +j.on, +this.j.to - +j.to);
		this.j /= j.size;
	}
	/// <summary>drop all data, zero jot</summary><remarks>implicit 'ref this'</remarks>
	public void Clear()
	{
		if (s.Length > 1024) { s = empty; j = On.J<X>(); }
		else { Span.Clear(); j.via = j.on; }
	}

	/// <returns>0 based span of array jot for read and write, and check jot</returns>
	public readonly Span<D> Span => new(s, +j.on, +j.size);
	/// <inheritdoc cref="IArr{X,D,On}.Jot(Jot{X})"/>
	public readonly Arr<X, D, On> Jot(Jot<X> j) => new(s, (Jot<X>)this.j.At(j - On.X<X>()));
	public readonly IRead<X, D, ON> As<ON>() where ON : Const => new Arr<X, D, ON>(s, j);
	readonly ReadOnlySpan<D> IRead<X, D, On>.Span => Span;
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s[x];
	}
	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		int x = +j.on; X o = On.X<X>() + -x;
		for (; x <= +j.to; x++) yield return (s[x], o + x);
	}
	public abstract class Enum : IEnum<D>
	{
		protected Arr<X, D, On> s;
		/// <summary>enumerate this array, jot to and via may change</summary>
		public IEnumerator<D> GetEnumerator()
		{
			for (int x = +s.j.on; x <= +s.j.to; x++) yield return s.s[x];
		}
		/// <summary>enumerate this array, jot to and via may change</summary>
		public IEnumerable<(D d, X x)> Each()
		{
			int x = +s.j.on; X o = s.on + -x;
			for (; x <= +s.j.to; x++) yield return (s.s[x], o + x);
		}
	}

	/// <summary>se <see cref="Span.BinarySearch{T}()"/> to search data in this array jot</summary>
	/// <returns>typed index if found, or throw exception</returns>
	public readonly X BinFind(D d)
		=> Span.BinarySearch(d, Comparer<D>.Default) is var x && x >= 0
			? on + x : throw new KeyNotFoundException();
	/// <summary>use <see cref="Span.BinarySearch{T}()"/> to search data in this array jot</summary>
	/// <returns>if found and typed index, or non-negative typed index to insert before</returns>
	public readonly bool BinFind(D d, out X x)
		=> Span.BinarySearch(d, Comparer<D>.Default) is var y && y >= 0
			? true._(x = on + y) : false._(x = on + ~y);
}

/// <summary>read write array jot at typed index; limited size of tails; use 'ref this' to change the jot;
/// X: typed index or int; On: which based</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles")]
public partial struct Buf<X, D, On> : IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
{
	/// <summary>actual rolling array 0 based in bufSize length, [index &amp; bufSize-1]</summary>
	readonly D[] s;
	/// <summary>jot of self, On.I based, vs <see cref="Arr{X,T,On}.j"/></summary>
	Jot<X> j;

	/// <summary>On.I based, may increase for limited size</summary><inheritdoc/>
	public readonly X on => j.on;
	public readonly X to => j.to;
	public readonly X via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	/// <summary>no overflow; &lt;= <see cref="bufSize"/></summary><inheritdoc/>
	public readonly X size => j.size;
	public readonly Jot<X> jot => j;
	/// <returns>limited size of tails, also the actual array length; >= <see cref="size"/></returns>
	public readonly X bufSize => default(X) + (s?.Length ?? 0);

	public readonly ref D this[X x] => ref s[j.At(+x - +j.on) & s.Length - 1];
	public readonly ref D head => ref s[j.any ? +j.on & s.Length - 1 : throw new ArithmeticException()];
	public readonly ref D tail => ref s[j.any ? +j.to & s.Length - 1 : throw new ArithmeticException()];
	public readonly ref D Tail(X x) => ref s[j.AtBack(+x - On.I) & s.Length - 1];

	/// <summary>make a power of 2 >= z; 1 for z&lt;=1; except min or max int</summary>
	public static int BufSize(int z) => 1 << (32 - int.LeadingZeroCount(z - 1)); // 1<<32==1 for z<=1
	/// <summary>new array with limited size, jot is empty</summary>
	public Buf(X size) { s = +size > 0 ? new D[BufSize(+size)] : []; j = On.J<X>(); }
	/// <summary>new array of the actual array in <see cref="BufSize(int)"/> length, jot is empty</summary>
	public Buf(D[] s) { if (s.Length != BufSize(s.Length)) throw new(); this.s = s; j = On.J<X>(); }
	/// <summary>new array with limited size and jot</summary>
	public Buf(X size, Jot<X> j) : this(+size > 0 ? new D[BufSize(+size)] : [], j) { }
	/// <summary>array with jot of the actual array; length must be <see cref="BufSize(int)"/></summary>
	Buf(D[] s, Jot<X> j) { if (+j.size > s.Length) throw new(); this.s = s; this.j = j; }

	/// <summary>add a data after tail; on may increase</summary><remarks>implicit 'ref this'</remarks>
	public void Ad(D d) { More(default(X) + 1); s[+j.to & s.Length - 1] = d; }
	/// <summary>extend jot for more data after tail; on may increase</summary>
	/// <remarks>implicit 'ref this'</remarks>
	public void More(X z) { if (+(j *= z).size - s.Length is int oz && oz > 0) j.on += oz; }
	/// <summary>shrink jot for less data before tail; on may decrease</summary>
	/// <remarks>implicit 'ref this'</remarks>
	public void Less(X z) { X v = j.via + -z.zpos(); (+v - On.I).zpos(); j = (j.on.Min(v), .., v); }
	/// <summary>drop all data, zero jot</summary><remarks>implicit 'ref this'</remarks>
	public void Clear() { Array.Clear(s); j = On.J<X>(); }

	/// <returns>no rolling: true, jot 1 [on &amp; bufSize-1, to &amp; bufSize-1], jot 2 [0,0);<br/>
	/// rolling: false, jot 1 [on &amp; bufSize-1, bufSize-1], jot 2 [0, (t &amp; bufSize-1)+1]</returns>
	readonly bool split(out (int o1, int z1, int o2, int z2) x)
	{
		if (nil) return true._(x = default);
		int o = +j.on & s.Length - 1, t = +j.to & s.Length - 1; // (via & mask) may != (to & mask) + 1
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
	/// <summary>copy this into another span</summary>
	public readonly void CopyTo(Span<D> S)
	{
		split(out var x);
		new Span<D>(s, x.o1, x.z1).CopyTo(S); new Span<D>(s, x.o2, x.z2).CopyTo(S[x.z1..]);
	}

	/// <inheritdoc cref="IArr{X,D,On}.Jot(Jot{X})"/>
	public readonly Buf<X, D, On> Jot(Jot<X> j)
		=> new(s, (Jot<X>)(j.any ? this.j : (On.X<X>(), this.j.to)).At(j - j.on));
	public readonly IRead<X, D, ON> As<ON>() where ON : Const
		=> new Buf<X, D, ON>(s, j + (ON.X<X>() + -On.I));
	readonly IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);

	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerator<D> GetEnumerator()
	{
		for (int x = +j.on; x <= +j.to; x++) yield return s[x & s.Length - 1];
	}
	/// <summary>enumerate this array with a jot copy</summary>
	public readonly IEnumerable<(D d, X x)> Each()
	{
		for (X x = j.on; +x <= +j.to; x += 1) yield return (s[+x & s.Length - 1], x);
	}
}

/// <summary>read write array jot at typed index no need 'ref this' vs <see cref="Arr{X,T,On}"/>;
/// X: typed index or int; On: which based</summary>
public abstract partial class List<X, D, On, S> : Arr<X, D, On>.Enum, IArr<X, D, On>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
	where S : List<X, D, On, S>
{
	/// <inheritdoc cref="Arr{X,D,On}.on"/>
	public X on => s.on;
	/// <inheritdoc cref="Arr{X,D,On}.to"/>
	public X to => s.to;
	/// <inheritdoc cref="Arr{X,D,On}.via"/>
	public X via => s.via;
	/// <inheritdoc cref="Arr{X,D,On}.any"/>
	public bool any => s.any;
	/// <inheritdoc cref="Arr{X,D,On}.nil"/>
	public bool nil => s.nil;
	/// <inheritdoc cref="Arr{X,D,On}.size"/>
	public X size => s.size;
	/// <inheritdoc cref="Arr{X,D,On}.jot"/>
	public Jot<X> jot => s.jot;

	/// <inheritdoc cref="Arr{X,D,On}.this"/>
	public ref D this[X x] { get => ref s[x]; }
	/// <inheritdoc cref="Arr{X,D,On}.head"/>
	public ref D head => ref s.head;
	/// <inheritdoc cref="Arr{X,D,On}.tail"/>
	public ref D tail => ref s.tail;
	/// <inheritdoc cref="Arr{X,D,On}.Tail"/>
	public ref D Tail(X x) => ref s.Tail(x);

	/// <remarks/><inheritdoc cref="Arr{X,D,On}.Ad"/>
	public S Ad(D d) { s.Ad(d); return (S)this; }
	void IArr<X, D, On>.Ad(D d) => Ad(d);
	/// <remarks/><inheritdoc cref="Arr{X,D,On}.More"/>
	public S More(X z) { s.More(z); return (S)this; }
	/// <remarks/><inheritdoc cref="Arr{X,D,On}.Less"/>
	public S Less(X z) { s.Less(z); return (S)this; }
	/// <remarks/><inheritdoc cref="Arr{X,D,On}.Drop(X)"/>
	public S Drop(X x) { s.Drop(x); return (S)this; }
	/// <remarks/><inheritdoc cref="Arr{X,D,On}.Drop(Jot{X})"/>
	public S Drop(Jot<X> j) { s.Drop(j); return (S)this; }
	/// <remarks/><inheritdoc cref="Arr{X,D,On}.Clear"/>
	public virtual S Clear() { s.Clear(); return (S)this; }

	/// <inheritdoc cref="Arr{X,D,On}.Span"/>
	public Span<D> Span => s.Span;
	/// <inheritdoc cref="Arr{X,D,On}.Jot"/>
	public abstract S Jot(Jot<X> j);
	/// <inheritdoc cref="Arr{X,D,On}.As"/>
	public IRead<X, D, ON> As<ON>() where ON : Const => s.As<ON>();
	ReadOnlySpan<D> IRead<X, D, On>.Span => Span;
	IArr<X, D, On> IArr<X, D, On>.Jot(Jot<X> j) => Jot(j);
}
/// <inheritdoc/>
public class List0<X, D> : List<X, D, X0, List0<X, D>>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>empty array</summary>
	public List0() => s = new(); // used by List s = []
	/// <summary>new array of the array jot</summary>
	public List0(Arr<X, D, X0> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List0(X size) => s = new(size);
	/// <summary>new array of the data, like [..s], jot is full</summary>
	public List0(IEnumerable<D> s) => this.s = new(s);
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
	/// <summary>new array of the array jot</summary>
	public List1(Arr<X, D, X1> s) => this.s = s;
	/// <summary>new array with size, jot is full</summary>
	public List1(X size) => s = new(size);
	/// <summary>new array of the data, like [..s], jot is full</summary>
	public List1(IEnumerable<D> s) => this.s = new(s);
	/// <summary>new array with size and jot</summary>
	public List1(X size, Jot<X> j) => s = new(size, j);

	public override List1<X, D> Jot(Jot<X> j) => new(s.Jot(j));
}

/// <summary>const int, typed index, jot</summary>
public interface Const
{
	/// <returns>const int</returns>
	static abstract int I { get; }
	/// <returns>const typed index</returns>
	static abstract X X<X>() where X : IAdditionOperators<X, int, X>;
	/// <returns>const jot</returns>
	static abstract Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>;
}
/// <summary>int 0, typed index 0, <see cref="Jot{X}.Z"/></summary>
public struct X0 : Const
{
	/// <returns>int 0</returns>
	public static int I => 0;
	/// <returns>typed index 0</returns>
	public static X X<X>() where X : IAdditionOperators<X, int, X> => default;
	/// <inheritdoc cref="Jot{X}.Z"/>
	public static Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
		=> Jot<X>.Z;
}
/// <summary>int 1, typed index 1, <see cref="Jot{X}.l"/></summary>
public struct X1 : Const
{
	/// <returns>int 1</returns>
	public static int I => 1;
	/// <returns>typed index 1</returns>
	public static X X<X>() where X : IAdditionOperators<X, int, X> => default(X) + 1;
	/// <inheritdoc cref="Jot{X}.l"/>
	public static Jot<X> J<X>() where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
		=> Jot<X>.l;
}
