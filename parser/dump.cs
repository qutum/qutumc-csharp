//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
// synter.stack
[assembly: DebuggerTypeProxy(typeof(Dumps.Stack), Target = typeof((SerForm, int, object)))]

namespace qutum.parser;

using Kord = char;
using Nord = ushort;

[DebuggerDisplay("{x} :X<{typeof(_).Name,nq}>")]
public partial struct X<_>
{
}
[DebuggerDisplay("[ {+on}..{+to}..{+via} ) #{+size} {typeof(X).Name,nq}")]
public partial struct Jot<X>
{
}
[DebuggerDisplay("{On.I}{j} #{s?.Length}:{s?[0]}...")]
public partial struct Read<X, D, On>
{
}
[DebuggerDisplay("{On.I}{j} #{s?.Length}:{s?[0]}...")]
public partial struct Arr<X, D, On>
{
}
[DebuggerDisplay("{s}")]
public partial class List<X, D, On, L>
{
}

public static partial class Dumps
{
	[DebuggerDisplay("{d,nq}")]
	public struct Str
	{
		[DebuggerBrowsable(DebuggerBrowsableState.Never)]
		public string d;
		public override readonly string ToString() => d;
		public static implicit operator string(Str d) => d.d;
		public static explicit operator Str(string d) => new() { d = d };
	}
}

public partial struct Lexi<K>
{
	public override readonly string ToString() => Dumper(null);

	public readonly string Dumper(Func<object, object> dumper) =>
		new StrMake(out var s) + key + (err < 0 ? "!" : err > 0 ? "?" : value != null ? "=" : "")
		+ (value != null ? s + (dumper?.Invoke(value) ?? value.ToString()) : s);
}

public partial class Lexier<K>
{
	public string Dumper(Func<object, object> dumper = null)
		=> string.Join(" ", lexs.Select(t => t.Dumper(dumper)));
}

public partial class LexGram<K>
{
	public void Dump()
	{
		using var env = EnvWriter.Use();
		env.WriteLine($"{nameof(LexGram<>)}:");
		foreach (var prod in prods) {
			env.Write($".k({prod.key})");
			foreach (var wad in prod) {
				env.Write(wad.redo ? "\n  .redo" : "\n  .w");
				foreach (var alt in wad) {
					env.Write("[");
					foreach (var (c, cx) in alt.Each()) {
						if (c.one.size > 0) env.Write($"(One)\"{c.one}\"");
						else env.Write($"\"{c.str}\"");
						if (c.dup) env.Write(",..");
						if (cx < alt.to) env.Write(",");
					}
					env.Write(alt.loop ? "].loop" : "]");
				}
			}
			env.WriteLine();
		}
	}
}
public partial class LerMaker<K>
{
	private static partial string Kw(K key, Wadx wad) => $"{key}.{wad}";

	static void Dump(LerUnit<K> u, string pre, Dictionary<LerUnit<K>, bool> us = null)
	{
		using var env = EnvWriter.Use();
		var usNull = us == null;
		us ??= [];
		us[u] = false; // dumped
		if (u.index == 1)
			env.WriteLine($"{nameof(LerUnit<>)}:");
		env.WriteLine($"{u.index}: {Kw(u)} " + $"{(
			u.how.X(out var x) ? "back" + x : u.how.Is(UnitHow.match) ? "ok" : "err"
			)}:{u.go.index} < {pre}");
		if (!us.ContainsKey(u.go))
			us[u.go] = true; // not dumped yet
		if (u.next == null)
			return;
		foreach (var n in u.next.Where(n => n != null).Distinct()) {
			var s = u.next.Select((nn, b) => nn != n ? null : ByteSet.Esc((byte)b))
				.Where(x => x != null);
			using var _ = EnvWriter.Indent("  ");
			if (n == u)
				env.WriteLine($"dup < {string.Join(' ', s)}");
			else
				Dump(n, string.Join(' ', s), us);
		}
	Go: if (usNull)
			foreach (var go in us)
				if (go.Value) {
					Dump(go.Key, Kw(go.Key.key, go.Key.wad - 1), us);
					goto Go;
				}
	}
}

public partial class Tree<T>
{
	public T Dump(Func<Tree<T>, object> dumper = null, int after = 1)
	{
		bool first = prev == null && (up == null || after <= 0);
		bool last = next == null && (up == null || after > 0);
		string noInd = up == null && after == 0 ? "" : null;
		var t = head;
		for (; t != null && (dumpOrder == 0 ? t == head : dumpOrder < 0); t = t.next)
			using (var env = EnvWriter.Indent(noInd ?? (first ? "  " : "| ")))
				t.Dump(dumper, -1);
		using (var env = noInd != null ? EnvWriter.Indent(noInd, "   ") : EnvWriter.Indent(
				after > 0 ? first ? "- " : "\\ " : last ? "- " : "/ ",
				t != null ? last ? "  |  " : "| |  " : last ? "     " : "|    "))
			env.WriteLine(dumper?.Invoke(this) ?? this);
		for (; t != null; t = t.next)
			using (var env = EnvWriter.Indent(noInd ?? (last ? "  " : "| ")))
				t.Dump(dumper, 1);
		if (up == null && prev == null)
			for (t = next; t != null; t = t.next)
				t.Dump(dumper, after);
		return (T)this;
	}

	// preorder >0, inorder 0, postorder <0
	public virtual int dumpOrder => 1;
}

public partial class Synt<N, T, L>
{
	public object dump;

	public string Dumper(StrMake s, Func<Synt<N, T, L>, object> dumper = null) =>
		(s.s != null ? s : s = new()) + j.on + ':' + j.via
		+ (err > 0 ? "!!" : err < 0 ? "!" : "")
		+ (info is Synt<N, T, L> or null ? s : s + ' ' + info) + " : " + (dump ?? name)
		+ (info is Synt<N, T, L> t ? s + '\n' + (dumper?.Invoke(t) ?? t) : s);

	public override string ToString() => Dumper(default);
}

public partial class SerAlt<N>
{
	public object dump;

	public override string ToString() => dump as string ?? (string)
		(dump is Func<string> d ? dump = d() : dump is Func<object, string> dd ? dump = dd(this)
		: dump?.ToString() ?? label ?? name + " alt");
}
[DebuggerTypeProxy(typeof(Dumps.Form))]
public partial class SerForm
{
	public object dump;

	public override string ToString() => dump as string ?? (string)
		(dump is Func<string> d ? dump = d() : dump is Func<object, string> dd ? dump = dd(this)
		: dump?.ToString() ?? base.ToString());
}
public static partial class Dumps
{
	public struct Form
	{
		[DebuggerBrowsable(DebuggerBrowsableState.Never)]
		public string dump;
		[DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
		public Str[] s;
		public Str err;

		public Form(SerForm f)
		{
			if (f.dump is Form d)
				(dump, s) = (d.dump, d.s);
			else // DebuggerDisplay stupidly ignored for DebuggerTypeProxy
				(_, _, _) = (s = [.. f.ToString().Split('\n').Select(s => (Str)s)],
					dump = $"form {f.index} size {s?.Length}",
					f.dump = this);
			err = (Str)f.err;
		}
		public override readonly string ToString() => dump;
	}

	[DebuggerDisplay("title")] // DebuggerDisplay stupidly ignored for DebuggerTypeProxy
	public struct Stack((SerForm form, int loc, object synt) d)
	{
		[DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
		public SerForm form = d.form;
		public object synt = d.synt;

		public override readonly string ToString() => $"@{d.loc} {form}"; // still ignored
	}
}

public partial class Synter<K, L, N, T, Ler>
{
	public int dump = 1; // least: 0, and line column: 1, and lexs: 2, and alts: 3
	public Func<object, string> dumper;

	protected virtual void InitDump()
	{
		dumper = Dumper;
		foreach (var (f, fx) in forms.Each())
			f.dump ??= (Func<object, string>)Dumper;
	}

	public virtual string Dumper(object d)
	{
		if (d is Kord key) return key == default ? "eor" : ByteSet.Esc(key);
		if (d is Nord name) return ByteSet.Esc((char)name);
		if (d is SerForm f) {
			StrMake s = new(); Altx r;
			if (dumper != Dumper)
				s += dumper(d);
			if (f.other.yes)
				_ = s - '\n' + "  redu " + f.other + " " + alts[f.other];
			foreach (var (g, k) in f.goKs.Yes())
				_ = s - '\n' + Dumper(k) + (g.X(out Formx fx, out Altx ax) ? s + " shift " + fx
						: s + " redu " + (r = ax) + " " + alts[r]);
			foreach (var (g, n) in f.goNs.Yes())
				_ = s - '\n' + Dumper(n) + " go " + g;
			foreach (var (a, want) in f.recs)
				_ = s - '\n' + "recover " + a + '_' + want + ' ' + alts[a];
			return s;
		}
		if (dump > 0 && d is T t) {
			StrMake s = default;
			if (t.j.on >= 0 && t.dump is not Dumps.Str && dump >= 2) {
				_ = (s = new()) + (t.dump ?? t.name.ToString()) + " :";
				foreach (var lex in ler.arr.Jot(t.j))
					_ = s + ' ' + lex;
				t.dump = (Dumps.Str)(string)s;
				s.s.Clear();
			}
			return t.Dumper((ler as LerLine<byte, Lexi<K>>)?
				.LineCol((Jot<X<Lexi<K>>>)(object)t.j) is var (l, c)
				? (s.s != null ? s : new()) + l.on + '.' + c.on + ':' + l.to + '.' + c.via
				: s, Dumper);
		}
		return d.ToString();
	}
}

public partial class SynGram<K, N>
{
	public partial class Alt
	{
		public override string ToString()
		{
			var s = new StrMake() + name + " =";
			foreach (var con in this)
				s = s + ' ' + SerMaker<K, N>.Dumper_(con);
			return s + "  "
				+ (clash.E(out var c) ? c switch {
					AltClash.reject => "",
					AltClash.left => "<",
					AltClash.right => ">",
					_ => throw new()
				} : "^") + (rec ? "!!" : "")
				+ synt switch {
					AltSynt.ser => "",
					AltSynt.omit => "-",
					AltSynt.left => "(",
					AltSynt.right => ")",
					AltSynt.make => "+",
					_ => throw new()
				} + (lex.yes ? s + '.' + lex : s) + ' ' + label;
		}
	}
}
public partial class SerMaker<K, N>
{
	public bool dump = true;

	public static string Dumper_(object d)
	{
		StrMake s = default;
		if (d is SynGram<K, N>.Con con)
			d = con.K(out _) ? con.k : con.n;
		if (d is K key)
			return key.Equals(default(K)) ? "eor" : ByteSet.Esc(key);
		if (d is (IEnumerable<K> keys2, StrMake s2))
			(d, s) = (keys2, s2);
		if (d is IEnumerable<K> keys) {
			var ss = s.s == null; if (ss) s = new();
			foreach (var k in keys)
				_ = s - ' ' + (k.Equals(default(K)) ? "eor" : ByteSet.Esc(k));
			return ss ? s : null;
		}
		return d.ToString();
	}

	public string Dumper(object d)
	{
		if (d is SerForm f) {
			StrMake s = new();
			foreach (var (a, want, heads, clo) in forms[f.index].Is)
				_ = s - '\n' + want + "_ " + a + "  " + Dumper_((KeySet(heads), s)) + "  :" + clo;
			return s;
		}
		return Dumper_(d);
	}

	public void Dump(object d)
	{
		if (d is Arr<Formx, Form, X1> forms)
			using (var env = EnvWriter.Use())
				env.WriteLine($"forms: {forms.size} (max {(
					forms.Select(f => f.Is.size).Max())} items)");
		else if (d is (Dictionary<Clash, (KordxS keys, XX<Formx, Altx> go)> clashs,
				bool detail, int solvez)) {
			using var env = EnvWriter.Use();
			env.WriteLine(detail ? $"clashes: {clashs.Count} ({solvez} solved)"
						: $"unsolved clashes: {clashs.Count} (besides {solvez} solved)");
			foreach (var ((c, (keys, go)), cx) in clashs.Each(1)) {
				env.Write(cx + (go.yes ? " :: " : "  : "));
				env.WriteLine(Dumper_(KeySet(keys)));
				using var _ = EnvWriter.Indent("\t\t");
				foreach (var a in c.redus)
					env.WriteLine($"{(go.Is(a) ? "REDU" : "redu")} {a}  {alts[a]}");
				foreach (var a in c.shifts)
					env.WriteLine($"{(go.X(out Formx _) ? "SHIFT" : "shift")} {a}  {alts[a]}");
			}
		}
	}
}
