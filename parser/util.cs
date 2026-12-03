//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace qutum.parser;

public static partial class Extension
{
	/// <summary>cast int jot to typed jot</summary>
	public static Jot<X<_>> X<_>(this Jot j) => ((X<_>)j.on, (X<_>)j.via);

	public static X<_> Min<_>(this X<_> a, X<_> b) => a < b ? a : b;
	public static X<_> Max<_>(this X<_> a, X<_> b) => a < b ? b : a;
	/// <summary>if &lt; z then ++i, may == z</summary><returns>out i &lt; z</returns>
	public static bool IncLess(this ref int i, int z) => i < z && ++i < z;
	/// <summary>if &lt; z then ++i, may == z</summary><returns>out i &lt; z</returns>
	public static bool IncLess<_>(this ref X<_> i, int z) => +i < z && +(++i) < z;
	///// <summary>if &lt; z then i += 1, may == z</summary><returns>in i &lt; z</returns>
	//public static bool LessInc(this ref int i, int z) => i < z && i < ++i;
	///// <summary>if &lt; z then i += 1, may == z</summary><returns>in i &lt; z</returns>
	//public static bool LessInc<_>(this ref X<_> i, int z) => +i < z && +i < +(++i);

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
		public Arr<X, T, X0> ToArr<X>(X _ = default)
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
