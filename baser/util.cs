//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.baser;

/// <summary>enum or typed index, enum should &lt; 0, index should >= 0;
/// TE: enum, TX: typed index or int</summary>
public readonly partial struct EX<TE, TX>
	where TE : Enum where TX : IUnaryPlusOperators<TX, int>, IAdditionOperators<TX, int, TX>
{
	/// <summary>&lt; 0: enum, >=0: index</summary>
	readonly int i;

	private EX(TE e) => i = (int)(ValueType)e;
	private EX(TX x) => i = +x;
	/// <summary>save enum &lt; 0 (>= 0 become index)</summary>
	public static implicit operator EX<TE, TX>(TE e) => new(e);
	/// <summary>save index >= 0 (&lt; 0 become enum)</summary>
	public static implicit operator EX<TE, TX>(TX x) => new(x);

	/// <returns>!= 0</returns>
	public bool yes => i != 0;
	/// <returns>== 0</returns>
	public bool no => i == 0;
	/// <returns>true and out the enum if this &lt; 0, or false and out enum 0</returns>
	public bool E(out TE e) => i < 0 ? true._(e = (TE)(object)i) : false._(e = default);
	/// <returns>true and out the index if this >= 0, or false and out index 0</returns>
	public bool X(out TX x) => i >= 0 ? true._(x = default(TX) + i) : false._(x = default);
	/// <returns>true and out the enum and index 0 if this &lt; 0,
	/// or false and out enum 0 and the index</returns>
	public bool E(out TE e, out TX x) => i < 0 ? true._(e = (TE)(object)i, x = default)
												: false._(x = default(TX) + i, e = default);
	/// <returns>true and out the index and enum 0 if this >= 0,
	/// or false and out index 0 and the enum</returns>
	public bool X(out TX x, out TE e) => i >= 0 ? true._(x = default(TX) + i, e = default)
												: false._(e = (TE)(object)i, x = default);
	/// <returns>this == the enum even if >= 0</returns>
	public bool Is(TE e) => i == (int)(ValueType)e;
	/// <returns>this == the index even if &lt; 0</returns>
	public bool Is(TX x) => i == +x;
	/// <summary>load enum even if >= 0</summary>
	public static explicit operator TE(EX<TE, TX> ex) => (TE)(object)ex.i;
	/// <summary>load index even if &lt; 0</summary>
	public static explicit operator TX(EX<TE, TX> ex) => default(TX) + ex.i;
}

/// <summary>A typed index or B typed index, both should > 0;
/// A: typed index, B: typed index, one int allowed</summary>
public readonly partial struct XX<A, B>
	where A : IUnaryPlusOperators<A, int>, IAdditionOperators<A, int, A>
	where B : IUnaryPlusOperators<B, int>, IAdditionOperators<B, int, B>
{
	/// <summary>> 0: A index, &lt; 0: -(B index), 0: no</summary>
	readonly int i;

	private XX(A a) => i = +a;
	private XX(B b) => i = -+b;
	/// <summary>save A index > 0 (&lt; 0 become B index)</summary>
	public static implicit operator XX<A, B>(A a) => new(a);
	/// <summary>save -(B index > 0) (&lt; 0 becomd A index)</summary>
	public static implicit operator XX<A, B>(B b) => new(b);

	/// <returns>!= 0</returns>
	public bool yes => i != 0;
	/// <returns>== 0</returns>
	public bool no => i == 0;
	/// <returns>true and out the A index if this > 0, or false and out 0</returns>
	public bool X(out A a) => i > 0 ? true._(a = default(A) + i) : false._(a = default);
	/// <returns>true and out the B index if -this > 0, or false and out 0</returns>
	public bool X(out B b) => i < 0 ? true._(b = default(B) + -i) : false._(b = default);
	/// <returns>true and out the A index and B index 0 if this > 0,
	/// or false and out A index 0 and the B index</returns>
	public bool X(out A a, out B b) => i > 0 ? true._(a = default(A) + i, b = default)
											: false._(b = default(B) + -i, a = default);
	/// <returns>true and out the B index and A index 0 if -this > 0,
	/// or false and out B index 0 and the A index</returns>
	public bool X(out B b, out A a) => i < 0 ? true._(b = default(B) + -i, a = default)
											: false._(a = default(A) + i, b = default);
	/// <returns>this == the A index even if &lt;= 0</returns>
	public bool Is(A a) => i == +a;
	/// <returns>-this == the B index even if &lt;= 0</returns>
	public bool Is(B b) => i == -+b;
	/// <summary>load A index even if &lt;= 0</summary>
	public static explicit operator A(XX<A, B> xx) => default(A) + xx.i;
	/// <summary>load B index even if &lt;= 0</summary>
	public static explicit operator B(XX<A, B> xx) => default(B) + -xx.i;
}

public static partial class Util
{
	/// <returns>bool ignoring other arguments</returns>
	public static bool _<A>(this bool ok, A _) => ok;
	/// <returns>bool ignoring other arguments</returns>
	public static bool _<A, B>(this bool ok, A _, B __) => ok;
	/// <returns>bool ignoring other arguments</returns>
	public static bool _<A, B, C>(this bool ok, A _, B __, C ___) => ok;

	/// <returns>x >= 0, or throw an exception</returns>
	public static int zpos<X>(this X x) where X : IUnaryPlusOperators<X, int> => (int)checked((uint)+x);
	/// <returns>the minimum of a and b</returns>
	public static X Min<X>(this X a, X b) where X : IUnaryPlusOperators<X, int>
			=> +a < +b ? a : b;
	/// <returns>the maximum of a and b</returns>
	public static X<_> Max<_>(this X<_> a, X<_> b) => a < b ? b : a;
	/// <summary>if x &lt; to then ++x, so x may == to, return if x increased</summary>
	public static bool IncTo<X>(this ref X x, X to)
		where X : struct, IAdditionOperators<X, int, X>, IComparisonOperators<X, X, bool>
		=> x < to && true._(x += 1);
	/// <summary>if x &lt; via then ++x, so x may == via, return out x &lt; via</summary>
	public static bool IncVia<X>(this ref X x, X via)
		where X : struct, IAdditionOperators<X, int, X>, IComparisonOperators<X, X, bool>
		=> x < via && (x += 1) < via;

	extension<D>(IEnumerable<D> s)
	{
		/// <summary>enumerate data, the <see cref="on"/> based index</summary>
		public IEnumerable<(D d, int x)> Each(int on = 0)
		{
			foreach (var d in s) yield return (d, on++);
		}
		/// <summary>enumerate data, the <see cref="On"/> based index</summary>
		public IEnumerator<(D d, X<D> x)> Each<On>() where On : Const
		{
			X<D> x = On.X<X<D>>();
			foreach (var d in s) yield return (d, x++);
		}
		/// <summary>convert data to dictionary, data as key,
		/// call 'value' with data and exist value to set new value</summary>
		public Dictionary<D, V> ToDict<V>(Func<D, V, V> value)
		{
			var kv = new Dictionary<D, V>();
			foreach (var d in s) {
				kv.TryGetValue(d, out var v); kv[d] = value(d, v);
			}
			return kv;
		}
		/// <summary>convert data to dictionary, call 'key' with data to get key,
		/// call 'value' with key and exist value to set new value</summary>
		public Dictionary<K, V> ToDict<K, V>(Func<D, K> key, Func<K, V, V> value)
		{
			var kv = new Dictionary<K, V>();
			foreach (var d in s) {
				var k = key(d); kv.TryGetValue(k, out var v); kv[k] = value(k, v);
			}
			return kv;
		}
		/// <summary>convert data to dictionary that count number of each data</summary>
		public Dictionary<D, int> ToCount() => s.ToDict<D, int>((d, z) => z + 1);
	}
	extension<D>(IEnumerable<D> s) where D : struct
	{
		/// <summary>enumerate data, append null if no data</summary>
		public IEnumerable<D?> May()
		{
			var S = s.GetEnumerator();
			if (S.MoveNext())
				do yield return S.Current;
				while (S.MoveNext());
			else yield return null;
		}
		/// <returns>head of data passed check, or null if no data passed</returns>
		public D? Head(Func<D, bool> If)
		{
			foreach (var d in s) if (If(d)) return d;
			return null;
		}
	}
	/// <summary>enumerate data, add to the set, return if any data added</summary>
	public static bool Adds<D>(this ISet<D> s, IEnumerable<D> add)
	{
		if (add == null) return false;
		var z = s.Count; s.UnionWith(add); return s.Count > z;
	}
}

/// <summary><see cref="IEnumerable{}"/>, default <see cref="IEnumerable"/> methods</summary>
public interface IEnum<out D> : IEnumerable<D> where D : allows ref struct
{
	/// <summary>default <see cref="IEnumerable.GetEnumerator"/>,
	/// call <see cref="IEnumerable{}.GetEnumerator"/></summary>
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
/// <summary><see cref="IEnumerator{}"/>, default <see cref="IEnumerator"/> methods</summary>
public interface IEnumer<out D> : IEnumerator<D>
{
	/// <summary>default <see cref="IEnumerator.Current"/>, call <see cref="IEnumerator{}.Current"/></summary>
	object IEnumerator.Current => Current;
	/// <summary>default <see cref="IEnumerator.Reset"/>, throw an exception</summary>
	void IEnumerator.Reset() => throw new NotSupportedException();
}

/// <summary>tree node with four direction uncyclic links</summary>
public partial class Tree<T> : IEnum<T> where T : Tree<T>
{
	/// <summary>parent node; if null, this is root or one root of forest</summary>
	public T up;
	/// <summary>previous sibling node; if not null: prev.next == this;
	/// if null and up not null: up.head == this</summary>
	public T prev;
	/// <summary>next sibling node; if not null: next.prev == this;
	/// if null and up not null: up.tail == this</summary>
	public T next;
	/// <summary>head of sub nodes; if null: tail == null;
	/// if not null: head.up == this && head.prev == null && tail != null </summary>
	public T head;
	/// <summary>tail of sub nodes; if null: head == null;
	/// if not null: tail.up == this && tail.next == null && head != null</summary>
	public T tail;

	/// <returns>the most previous sibling, also up.head if up not null</returns>
	public T First()
	{
		if (up != null)
			return up.head;
		var t = (T)this;
		while (t.prev != null)
			t = t.prev;
		return t;
	}
	/// <returns>the most next sibling, also up.tail if up not null</returns>
	public T Last()
	{
		if (up != null)
			return up.tail;
		var t = (T)this;
		while (t.next != null)
			t = t.next;
		return t;
	}

	/// <summary>cut this from up and siblings, to be a single root</summary>
	/// <returns>this</returns>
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

	/// <summary>append t and all siblings after this.Last; this must be root, t must be first root</summary>
	/// <returns>this</returns>
	public T Append(T t)
	{
		if (t == null)
			return (T)this;
		Debug.Assert(up == null && t.up == null && t.prev == null);
		(t.prev = Last()).next = t;
		return (T)this;
	}
	/// <summary>cut all t subs from t, append them after this.Last; this must be root</summary>
	/// <returns>this</returns>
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

	/// <summary>add t and all siblings after this.tail; t must be first root</summary>
	/// <returns>this</returns>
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
	/// <summary>add t and all siblings before this.head; t must be first root</summary>
	/// <returns>this</returns>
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
	/// <summary>cut all t subs from t, add them after this.tail</summary>
	/// <returns>this</returns>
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

/// <summary>bit set of 0 based typed indexes; X: typed index or int</summary>
public struct BitSet<X>() : IJot<X>, IEnum<X>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	/// <summary>one bit one index, [0] for 0 to 63, [1] for 64 to 127...</summary>
	ulong[] bits = [];
	public readonly X on => default;
	public readonly X to => via + -1;
	/// <summary>extended bits index</summary>
	public readonly X via => on + (bits.Length << 6);
	public readonly bool any => bits.Length > 0;
	public readonly bool nil => bits.Length == 0;
	public readonly X size => via;
	public readonly Jot<X> jot => (on, to);
	/// <returns>if bit x is 1</returns>
	public readonly bool this[X x] => (bits[+x >> 6] & 1UL << (+x & 63)) != 0;

	/// <summary>extend bits for index [0,via), extended bits are 0, size may > via</summary>
	public BitSet<X> Use(X via)
	{
		var n = (+via + 63) >> 6;
		if (n > bits.Length) Array.Resize(ref bits, n);
		return this;
	}
	/// <summary>set bit x to 1</summary>
	public readonly BitSet<X> Yes(X x) { bits[+x >> 6] |= 1UL << (+x & 63); return this; }
	/// <summary>new bitset, <see cref="Use"/> with via, then <see cref="Yes"/> with x</summary>
	public static BitSet<X> One(X via, X x) => new BitSet<X>().Use(via).Yes(x);

	/// <summary>for each 1 bit of s, set this bits to 1</summary>
	public readonly bool Or(BitSet<X> s)
	{
		if (bits == s.bits) return false;
		var more = false;
		for (int x = 0; x < s.bits.Length; x++)
			more |= bits[x] != (bits[x] |= s.bits[x]);
		return more;
	}
	/// <summary>for each index of s, set this bits to 1</summary>
	public readonly BitSet<X> Or(IEnumerable<X> s)
	{
		foreach (var x in s ?? []) Yes(x);
		return this;
	}
	/// <summary>new bitset, for each 1 bit of this and s, set new bits to 1</summary>
	public readonly BitSet<X> NewOr(BitSet<X> s)
	{
		var p = bits; var q = s.bits; int m = p.Length, n = q.Length;
		if (m == 0 && n == 0) return this;
		if (p == q) return new() { bits = (ulong[])p.Clone() };
		if (m > n)
			(p, q, m, n) = (q, p, n, m);
		BitSet<X> copy = new() { bits = new ulong[n] };
		for (var x = 0; x < m; x++)
			copy.bits[x] = p[x] | q[x];
		Array.Copy(q, m, copy.bits, m, n - m);
		return copy;
	}

	/// <returns>if 1 bits of this and s are the same</returns>
	public readonly bool Same(BitSet<X> s)
	{
		if (bits == s.bits) return true;
		if (bits.Length != s.bits.Length) return false;
		for (var x = 0; x < bits.Length; x++)
			if (bits[x] != s.bits[x])
				return false;
		return true;
	}
	/// <returns>true and out the minimum 1 bits index, or false and out int.MaxValue if no 1 bit</returns>
	public readonly bool Min(out X min)
	{
		for (int x = 0, y = 0; x < bits.Length; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) return true._(min = default(X) + (x << 6 | y));
		return false._(min = default(X) + int.MaxValue);
	}
	/// <returns>the minimum 1 bits index, or throw exception if no 1 bit</summary>
	public readonly X Min() => Min(out var min) ? min : throw new KeyNotFoundException();
	/// <returns>true and out the maximum 1 bits index, or false and out int.MinValue if no 1 bit</returns>
	public readonly bool Max(out X max)
	{
		for (int x = bits.Length - 1, y = 63; x >= 0; x--, y = 63)
			for (ulong b = bits[x]; b != 0; b <<= 1, y--)
				if ((long)b < 0) return true._(max = default(X) + (x << 6 | y));
		return false._(max = default(X) + int.MinValue);
	}
	/// <returns>the maximum 1 bits index, or throw exception if no 1 bit</returns>
	public readonly X Max() => Max(out var max) ? max : throw new KeyNotFoundException();
	/// <summary>enumerate 1 bits indexes</summary>
	public readonly IEnumerator<X> GetEnumerator()
	{
		for (int x = 0, y = 0; x < bits.Length; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) yield return default(X) + (x << 6 | y);
	}

	public override readonly int GetHashCode()
		=> bits.Length == 0 ? HashCode.Combine(0) : HashCode.Combine(bits[0], bits[^1]);
}

/// <summary>string maker</summary>
public readonly struct Str
{
	internal readonly StringBuilder s;
	/// <summary>string length</summary>
	public int size => s.Length;
	public override string ToString() => s.ToString();

	public Str() => s = new();
	/// <summary>new string maker</summary>
	public static Str _ => new();
	/// <summary>new string maker and out it</summary>
	public static Str S(out Str s) => s = new();
	public static implicit operator Str(string d) => _ + d;
	public static implicit operator string(Str s) => s.ToString();

	/// <summary>add d to string maker</summary>
	public static Str operator +(Str s, object d)
	{
		if (d is not Str m) s.s.Append(d);
		else if (m.s != s.s) s.s.Append(m.s);
		return s;
	}
	/// <summary>add d to not empty string maker, such as separator</summary>
	public static Str operator -(Str s, object d) => s.s.Length > 0 ? s + d : s;
	/// <summary>add formatted data to string maker</summary>
	public Str F(string format, params ReadOnlySpan<object> args)
	{
		s.AppendFormat(format, args); return this;
	}
	/// <summary>enumerate data, add each to string maker with the separator;
	/// tail: add separator after tail data</summary>
	Str Multi(IEnumerable ds, char sep, bool tail)
	{
		var S = ds.GetEnumerator();
		if (!S.MoveNext()) return this;
		s.Append(S.Current);
		while (S.MoveNext()) s.Append(sep).Append(S.Current);
		if (tail) s.Append(sep);
		return this;
	}
	/// <summary>enumerate data, add each to string maker with the separator;
	/// separator after tail data</summary>
	public static Str operator +(Str s, (IEnumerable s, char sep) d) => s.Multi(d.s, d.sep, true);
	/// <summary>enumerate data, add each to string maker with the separator;
	/// no separator after tail data</summary>
	public static Str operator +(Str s, (char sep, IEnumerable s) d) => s.Multi(d.s, d.sep, false);

	public void Clear() => s.Clear();
}
public static partial class Util
{
	/// <summary>new string maker as s if s is only default; 'ref this'</summary>
	public static Str Use(ref this Str s) => s = s.s == null ? new() : s;
}

/// <summary>text writer with indents, support eol \n and \r\n</summary>
public class IndWriter(TextWriter write) : StringWriter, IDisposable
{
	protected TextWriter write = write;
	/// <summary>indent strings at indent level, [1] outermost; ind for next line, ind2 for more lines</summary>
	protected Arr<int, (string ind, string ind2), X1> indents = [];
	/// <summary>current line start, print all indents</summary>
	protected bool lineStart = true;

	/// <summary>add an innermost indent, one more level;
	/// if ind2 not null, ind for first line and ind2 for more lines</summary>
	public IndWriter Indent(string ind = "\t", string ind2 = null)
	{
		indents.Ad((ind.ToString(), ind2));
		return this;
	}

	/// <summary>drop the innermost indent, one less level</summary>
	protected override void Dispose(bool _)
	{
		if (indents.any)
			indents.Less(1);
	}

	public override void Flush()
	{
		base.Flush();
		foreach (var cs in GetStringBuilder().GetChunks()) {
			int x = 0, z = 0;
			while (z >= 0 && x < cs.Length) {
				z = cs.Span[x..].IndexOfAny('\n', '\r'); // content in this chunk before eol
				if (z != 0) {
					if (lineStart)
						foreach (var (i, y) in indents.Each()) {
							if (i.ind.Length > 0)
								Print(i.ind.AsMemory());
							if (i.ind2 != null)
								indents[y] = (i.ind2, null);
						}
					Print(z < 0 ? cs[x..] : cs.Slice(x, z));
					lineStart = false;
				}
				lineStart = z >= 0 && cs.Span[x + z] == '\n';
				if (lineStart) // skip \r
					Print("\n".AsMemory());
				x += z + 1;
			}
		}
		Print();
		GetStringBuilder().Clear();
	}

	protected virtual void Print(ReadOnlyMemory<char>? s) => write.Write(s);
	protected virtual void Print() => write.Flush();

	/// <summary>flush each line</summary>
	public override void WriteLine() { base.WriteLine(); Flush(); }
	/// <summary>flush each line</summary>
	public override void WriteLine(string value) { base.WriteLine(value); Flush(); }
}

/// <summary>utf text writer to ouside environment with indents</summary>
public class EnvWriter : IndWriter, IDisposable
{
	protected EnvWriter() : base(null)
	{
		Console.OutputEncoding = new UTF8Encoding(false, false);
		write = Console.Out;
		Console.SetOut(this);
	}
	protected override void Dispose(bool _)
	{
		base.Dispose(true);
		if (indents.nil) {
			Console.SetOut(write);
			try {
				if (pressKey && !Console.IsInputRedirected && GetConsoleProcessList(procs, 1) == 1) {
					Write("Press Any Key ... "); Flush(); // for console but debuger
					Console.ReadKey(true);
				}
			}
			catch (DllNotFoundException) { }
			write = null; env = null;
		}
	}

	static EnvWriter env;
	static bool pressKey;

	public static EnvWriter Use() => Indent("");
	public static EnvWriter Use(bool pressKey) { EnvWriter.pressKey = pressKey; return Use(); }
	public new static EnvWriter Indent(string ind = "\t", string ind2 = null)
		=> (EnvWriter)((IndWriter)(env ??= new())).Indent(ind, ind2);

	protected override void Print(ReadOnlyMemory<char>? s)
	{
		base.Print(s);
		if (Debugger.IsAttached) Debug.Write(s);
	}
	protected override void Print()
	{
		base.Print();
		if (Debugger.IsAttached) Debug.Flush();
	}

	[System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0079:Remove unnecessary suppression")]
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "SYSLIB1054")]
	[DllImport("kernel32.dll", SetLastError = false)]
	static extern uint GetConsoleProcessList(uint[] procs, uint n);
	static readonly uint[] procs = new uint[1];
}
