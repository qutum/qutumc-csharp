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
	readonly int i;

	private EX(TE e) => i = (int)(ValueType)e;
	private EX(TX x) => i = +x;
	public static implicit operator EX<TE, TX>(TE e) => new(e);
	public static implicit operator EX<TE, TX>(TX x) => new(x);

	public bool yes => i != 0;
	public bool no => i == 0;
	public bool E(out TE e) => i < 0 ? true._(e = (TE)(object)i) : false._(e = default);
	public bool X(out TX x) => i >= 0 ? true._(x = default(TX) + i) : false._(x = default);
	public bool E(out TE e, out TX x) => i < 0 ? true._(e = (TE)(object)i, x = default)
												: false._(x = default(TX) + i, e = default);
	public bool X(out TX x, out TE e) => i >= 0 ? true._(x = default(TX) + i, e = default)
												: false._(e = (TE)(object)i, x = default);
	public bool Is(TE e) => i == (int)(ValueType)e;
	public bool Is(TX x) => i == +x;
	public static explicit operator TE(EX<TE, TX> ex) => (TE)(object)ex.i;
	public static explicit operator TX(EX<TE, TX> ex) => default(TX) + ex.i;
}

public readonly partial struct XX<A, B>
	where A : IUnaryPlusOperators<A, int>, IAdditionOperators<A, int, A>
	where B : IUnaryPlusOperators<B, int>, IAdditionOperators<B, int, B>
{
	readonly int i;

	private XX(A a) => i = +a;
	private XX(B b) => i = -+b;
	public static implicit operator XX<A, B>(A a) => new(a);
	public static implicit operator XX<A, B>(B b) => new(b);

	public bool yes => i != 0;
	public bool no => i == 0;
	public bool X(out A a) => i > 0 ? true._(a = default(A) + i) : false._(a = default);
	public bool X(out B b) => i < 0 ? true._(b = default(B) + -i) : false._(b = default);
	public bool X(out A a, out B b) => i > 0 ? true._(a = default(A) + i, b = default)
											: false._(b = default(B) + -i, a = default);
	public bool X(out B b, out A a) => i < 0 ? true._(b = default(B) + -i, a = default)
											: false._(a = default(A) + i, b = default);
	public bool Is(A a) => i == +a;
	public bool Is(B b) => i == -+b;
	public static explicit operator A(XX<A, B> xx) => default(A) + xx.i;
	public static explicit operator B(XX<A, B> xx) => default(B) + -xx.i;
}

public static partial class Util
{
	public static bool _<A>(this bool ok, A _) => ok;
	public static bool _<A, B>(this bool ok, A _, B __) => ok;
	public static bool _<A, B, C>(this bool ok, A _, B __, C ___) => ok;

	public static int zpos<X>(this X x) where X : IUnaryPlusOperators<X, int> => (int)checked((uint)+x);
	public static X Min<X>(this X a, X b) where X : IUnaryPlusOperators<X, int>
			=> +a < +b ? a : b;
	public static X<_> Max<_>(this X<_> a, X<_> b) => a < b ? b : a;
	/// <summary>if x &lt; z then ++x, may == z</summary><returns>out x &lt; z</returns>
	public static bool IncLess<X>(this ref X x, X z)
		where X : struct, IAdditionOperators<X, int, X>, IComparisonOperators<X, X, bool>
		=> x < z && (x += 1) < z;
	/// <summary>if x &lt; max then ++x, may ==max</summary><returns>if x increased</returns>
	public static bool LessInc<X>(this ref X x, X max)
		where X : struct, IAdditionOperators<X, int, X>, IComparisonOperators<X, X, bool>
		=> x < max && true._(x += 1);

	public static bool Adds<D>(this ISet<D> s, IEnumerable<D> add)
	{
		if (add == null) return false;
		var z = s.Count; s.UnionWith(add); return s.Count > z;
	}

	extension<D>(IEnumerable<D> s)
	{
		/// <summary>enumerate data, '<see cref="on"/>' based index</summary>
		public IEnumerable<(D d, int x)> Each(int on = 0)
		{
			foreach (var d in s) yield return (d, on++);
		}
		/// <summary>enumerate data, <see cref="On"/> based index</summary>
		public IEnumerator<(D d, X<D> x)> Each<On>() where On : Const
		{
			X<D> x = On.X<X<D>>();
			foreach (var d in s) yield return (d, x++);
		}

		public Dictionary<D, V> ToDict<V>(Func<D, V, V> value)
		{
			var kv = new Dictionary<D, V>();
			foreach (var d in s)
				kv[d] = kv.TryGetValue(d, out var v) ? value(d, v) : value(d, default);
			return kv;
		}
		public Dictionary<K, V> ToDict<K, V>(Func<D, K> key, Func<K, V, V> value)
		{
			var kv = new Dictionary<K, V>();
			foreach (var d in s) {
				var k = key(d);
				kv[k] = kv.TryGetValue(k, out var v) ? value(k, v) : value(k, default);
			}
			return kv;
		}
		public Dictionary<D, int> ToCount() => s.ToDict<D, int>((d, z) => z + 1);
	}

	extension<D>(IEnumerable<D> s) where D : struct
	{
		/// <summary>enumerate data, append null if data is empty</summary>
		public IEnumerable<D?> May()
		{
			bool no = true;
			foreach (var d in s) { no = false; yield return d; }
			if (no) yield return null;
		}
		/// <returns>head of checked data, or null</returns>
		public D? Head(Func<D, bool> If)
		{
			foreach (var d in s) if (If(d)) return d;
			return null;
		}
	}
}

public interface IEnum<out D> : IEnumerable<D> where D : allows ref struct
{
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
public interface IEnumer<out D> : IEnumerator<D>
{
	object IEnumerator.Current => Current;
	void IEnumerator.Reset() => throw new NotSupportedException();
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

// 0 based bit set
public struct BitSet<X> : IJot<X>, IEnum<X>
	where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
{
	ulong[] bits;
	public readonly X on => default;
	public readonly X to => via + -1;
	public readonly X via => on + (len << 6);
	public readonly X size => via;
	public readonly bool any => len > 0;
	public readonly bool nil => len == 0;
	public readonly Jot<X> jot => (on, to);
	readonly int len => bits?.Length ?? 0;
	public override readonly int GetHashCode() => HashCode.Combine(bits?[0] ?? 0, bits?[^1] ?? 0);
	public readonly bool this[X x] => (bits[+x >> 6] & 1UL << (+x & 63)) != 0;

	public BitSet<X> Use(X via) { bits ??= new ulong[(+via + 63) >> 6]; return this; }
	public readonly BitSet<X> Yes(X x) { bits[+x >> 6] |= 1UL << (+x & 63); return this; }
	public readonly bool Or(BitSet<X> s)
	{
		if (bits == s.bits) return false;
		var more = false;
		for (int z = s.len, x = 0; x < z; x++)
			more |= bits[x] != (bits[x] |= s.bits[x]);
		return more;
	}
	public readonly BitSet<X> Or(IEnumerable<X> s)
	{
		foreach (var x in s ?? []) Yes(x);
		return this;
	}
	public readonly BitSet<X> NewOr(BitSet<X> s, bool may = false)
	{
		var p = bits; var q = s.bits; int m = len, n = s.len;
		if (may ? p == q || n == 0 : m == 0 && n == 0)
			return this;
		if (m > n)
			(p, q, m, n) = (q, p, n, m);
		BitSet<X> copy = new() { bits = new ulong[n] };
		for (var x = 0; x < m; x++)
			copy.bits[x] = p[x] | q[x];
		for (var x = m; x < n; x++)
			copy.bits[x] = q[x];
		return copy;
	}
	public readonly bool Same(BitSet<X> s)
	{
		if (bits == s.bits) return true;
		if (len != s.len) return false;
		for (var x = 0; x < bits.Length; x++)
			if (bits[x] != s.bits[x])
				return false;
		return true;
	}
	public static BitSet<X> One(X via, X x) => new BitSet<X>().Use(via).Yes(x);

	public readonly X Min()
	{
		for (int x = 0, y = 0; x < bits.Length; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) return default(X) + (x << 6 | y);
		return default(X) + int.MaxValue;
	}
	public readonly X Max()
	{
		for (int x = len - 1, y = 63; x >= 0; x--, y = 63)
			for (ulong b = bits[x]; b != 0; b <<= 1, y--)
				if ((long)b < 0) return default(X) + (x << 6 | y);
		return default(X) + int.MinValue;
	}
	public readonly IEnumerator<X> GetEnumerator()
	{
		for (int x = 0, y = 0; x < len; x++, y = 0)
			for (ulong b = bits[x]; b != 0; b >>= 1, y++)
				if ((b & 1ul) != 0) yield return default(X) + (x << 6 | y);
	}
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
	public StrMake F(string format, params ReadOnlySpan<object> args)
	{
		s.AppendFormat(format, args); return this;
	}

	public int size => s.Length;
	public override string ToString() => s.ToString();
}
public static partial class Util
{
	public static StrMake Use(ref this StrMake s) => s = s.s == null ? new() : s;
	public static StrMake Use(ref this StrMake s, out bool New) => s = (New = s.s == null) ? new() : s;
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
		if (output != null && indents.nil) {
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
	protected Arr<int, (string ind, string ind2), X1> indents = [];
	protected bool lineStart = true;

	public IndWriter Use() => Indent("");
	public IndWriter Indent(string ind = "\t", string ind2 = null)
	{
		indents.Ad((ind ?? throw new ArgumentNullException(nameof(ind)), ind2));
		return this;
	}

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
				z = cs.Span[x..].IndexOfAny('\n', '\r');
				if (z != 0) {
					if (lineStart) {
						foreach (var i in indents)
							if (i.ind?.Length > 0)
								Print(i.ind.AsMemory());
						foreach (var (i, y) in indents.Each())
							if (i.ind2 != null)
								indents[y] = (i.ind2, null);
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
	public override void WriteLine(string format, params ReadOnlySpan<object> arg)
	{
		base.WriteLine(format, arg); Flush();
	}
	public override void WriteLine(uint value) { base.WriteLine(value); Flush(); }
	public override void WriteLine(ulong value) { base.WriteLine(value); Flush(); }
	public override void WriteLine(ReadOnlySpan<char> buffer) { base.WriteLine(buffer); Flush(); }
	public override void WriteLine(StringBuilder value) { base.WriteLine(value); Flush(); }
}
