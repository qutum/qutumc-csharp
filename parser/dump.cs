//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
// synter.stack
[assembly: DebuggerTypeProxy(typeof(Dumper.Stack), Target = typeof((SerForm, int, object)))] // TODO X<L>

namespace qutum.parser;

using Kord = char;
using Nord = ushort;

[DebuggerDisplay("{x}:X<{typeof(_).Name,nq}>")]
public partial struct X<_>
{
}
[DebuggerDisplay("[{+on}..{+to}..{+via}) #{+size} {typeof(X).Name,nq}")]
public partial struct Jot<X>
{
}
[DebuggerDisplay("{On.I}{jot} {head?.ToString(),nq}..{tail?.ToString(),nq} {j}#{s.Length}")]
public partial struct Read<X, D, On>
{
}
[DebuggerDisplay("{On.I}{jot} {head?.ToString(),nq}..{tail?.ToString(),nq} {j}#{s?.Length}")]
public partial struct Arr<X, D, On>
{
}
[DebuggerDisplay("{On.I}{jot} {head?.ToString(),nq}..{tail?.ToString(),nq} {j}#{s?.Length}")]
public partial struct Buf<X, D, On>
{
}
[DebuggerDisplay("{s}")]
public partial class List<X, D, On, S>
{
}
[DebuggerDisplay("{no?(object)\"no\":E(out _)?typeof(TE).Name+'.'+(TE)this:(TX)this,nq}")]
public partial struct EX<TE, TX>
{
}
[DebuggerDisplay("{no?(object)\"no\":X(out A _)?(A)this:(B)this,nq}")]
public partial struct XX<A, B>
{
}

public static partial class Dumper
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
	public readonly string Dump(Func<object, string> dumpValue) =>
		new StrMake(out var s) + key
		+ (err < 0 ? "!" : err > 0 ? "?" : info != null ? "=" : "")
		+ (info != null ? s + (dumpValue?.Invoke(info) ?? info.ToString()) : s);

	public override readonly string ToString() => Dump(null);
}

[DebuggerDisplay("u{index}: {LerMaker<K>.Kw(this),nq}")]
partial class LerUnit<K>
{
}

public partial class Lexier<K>
{
	public string Dump(Func<object, string> dumpLexValue)
		=> string.Join(" ", lexs.Select(l => l.Dump(dumpLexValue)));
}

public partial class LexGram<K>
{
	public void Dumper()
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

	static void Dumper(List1<Unitx, LerUnit<K>> us, Unitx ux, string pre, Dictionary<Unitx, bool> xs = null)
	{
		using var env = EnvWriter.Use();
		var top = xs == null;
		xs ??= [];
		xs[ux] = false; // dumped
		var u = us[ux];
		if (u.x == us.on)
			env.WriteLine($"{nameof(LerUnit<>)}:");
		env.WriteLine($"{u.x}: {Kw(u)} " + $"{(
			u.how.X(out var x) ? "back" + x : u.how.Is(UnitHow.match) ? "ok" : "err"
			)}:{u.go} < {pre}");
		if (!xs.ContainsKey(u.go))
			xs[u.go] = true; // not dumped yet
		if (u.next == null)
			return;
		foreach (var n in u.next.Where(n => n.yes).Distinct()) {
			var s = u.next.Where((nn, _) => nn == n).Select((_, b) => ByteSet.Esc((byte)b));
			using var _ = EnvWriter.Indent("  ");
			if (n == u.x)
				env.WriteLine($"dup < {string.Join(' ', s)}");
			else
				Dumper(us, n, string.Join(' ', s), xs);
		}
	Go: if (top)
			foreach (var go in xs)
				if (go.Value) {
					Dumper(us, go.Key, Kw(us[go.Key].key, us[go.Key].wad - 1), xs);
					goto Go;
				}
	}
}

public partial class Tree<T>
{
	// preorder >0, inorder 0, postorder <0
	public virtual int dumpOrder => 1;

	public T Dumper(Func<Tree<T>, object> dumpTree = null, int after = 1)
	{
		bool first = prev == null && (up == null || after <= 0);
		bool last = next == null && (up == null || after > 0);
		string noInd = up == null && after == 0 ? "" : null;
		var t = head;
		for (; t != null && (dumpOrder == 0 ? t == head : dumpOrder < 0); t = t.next)
			using (var env = EnvWriter.Indent(noInd ?? (first ? "  " : "| ")))
				t.Dumper(dumpTree, -1);
		using (var env = noInd != null ? EnvWriter.Indent(noInd, "   ") : EnvWriter.Indent(
				after > 0 ? first ? "- " : "\\ " : last ? "- " : "/ ",
				t != null ? last ? "  |  " : "| |  " : last ? "     " : "|    "))
			env.WriteLine(dumpTree?.Invoke(this) ?? this);
		for (; t != null; t = t.next)
			using (var env = EnvWriter.Indent(noInd ?? (last ? "  " : "| ")))
				t.Dumper(dumpTree, 1);
		if (up == null && prev == null)
			for (t = next; t != null; t = t.next)
				t.Dumper(dumpTree, after);
		return (T)this;
	}
}

public partial class Synt<N, T, L>
{
	public object dump;
	public string Dump(StrMake s, Func<Synt<N, T, L>, object> dumpInfoSynt) =>
		s.Use() + j.on + ':' + j.to
		+ (err > 0 ? "!!" : err < 0 ? "!" : "")
		+ (info is Synt<N, T, L> or null ? s : s + ' ' + info) + " : " + (dump ?? name)
		+ (info is Synt<N, T, L> t ? s + '\n' + (dumpInfoSynt?.Invoke(t) ?? t) : s);

	public override string ToString() => Dump(default, null);
}

public partial class SerAlt<N>
{
	public object dump;
	public override string ToString() => dump as string
		?? (string)(dump is Func<string> d ? dump = d()
			: dump is Func<object, string> dd ? dump = dd(this)
			: dump?.ToString() ?? label ?? name + " alt");
}
[DebuggerTypeProxy(typeof(Dumper.Form))]
public partial class SerForm
{
	public object dump;
	public override string ToString() => dump as string
		?? (string)(dump is Func<string> d ? dump = d()
			: dump is Func<object, string> dd ? dump = dd(this)
			: dump?.ToString() ?? base.ToString());
}
public static partial class Dumper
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
	public struct Stack((SerForm form, int ton, object synt) d) // TODO X<L>
	{
		[DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
		public SerForm form = d.form;
		public object synt = d.synt;

		public override readonly string ToString() => $"@{d.ton} {form}"; // still ignored
	}
}

public partial class Synter<K, L, N, T, Ler>
{
	public int dump = 1; // least: 0, and line column: 1, and lexs: 2, and alts: 3
	public Func<object, string> dumps;

	protected virtual void InitDump()
	{
		dumps = Dumps;
		foreach (var (f, fx) in forms.Each())
			f.dump ??= (Func<object, string>)Dumps;
	}

	public virtual string Dumps(object d)
	{
		if (d is Kord key) return key == default ? "eor" : ByteSet.Esc(key);
		if (d is Nord name) return ByteSet.Esc((char)name);
		if (d is SerForm f) {
			StrMake s = new(); Altx r;
			if (dumps != Dumps)
				s += dumps(d);
			if (f.other.yes)
				_ = s - '\n' + "  redu " + f.other + " " + alts[f.other];
			foreach (var (g, k) in f.goKs.Yes())
				_ = s - '\n' + Dumps(k) + (g.X(out Formx fx, out Altx ax) ? s + " shift " + fx
						: s + " redu " + (r = ax) + " " + alts[r]);
			foreach (var (g, n) in f.goNs.Yes())
				_ = s - '\n' + Dumps(n) + " go " + g;
			foreach (var (a, want) in f.recs)
				_ = s - '\n' + "recover " + a + '_' + want + ' ' + alts[a];
			return s;
		}
		if (dump > 0 && d is T t) {
			StrMake s = default;
			if (t.j.on >= 0 && t.dump is not Dumper.Str && dump >= 2) {
				_ = s.Use() + (t.dump ?? t.name.ToString()) + " :";
				foreach (var lex in ler.Lexs.Jot(t.j))
					_ = s + ' ' + lex;
				t.dump = (Dumper.Str)(string)s;
				s.s.Clear();
			}
			if ((ler as LerLine<byte, Lexi<K>>)?.LineCol((Jot<X<Lexi<K>>>)(object)t.j) is var (lco, lct, _))
				return t.Dump(s.Use() + lco.line + '.' + lco.col + ':' + lct.line + '.' + lct.col, Dumps);
			return t.Dump(s, Dumps);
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
				s = s + ' ' + Dumps(con);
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

	public static string Dumps(object d)
	{
		StrMake s = default;
		if (d is Con con)
			d = con.K(out var _) ? con.k : con.n;
		if (d is K key)
			return key.Equals(default(K)) ? "eor" : ByteSet.Esc(key);
		if (d is (IEnumerable<K> keys2, StrMake s2))
			(d, s) = (keys2, s2);
		if (d is IEnumerable<K> keys) {
			s.Use(out var New);
			foreach (var k in keys)
				s = s - ' ' + (k.Equals(default(K)) ? "eor" : ByteSet.Esc(k));
			return New ? s : null;
		}
		return d.ToString();
	}
}

public partial class SerMaker<K, N>
{
	public bool dumper = true;

	public string Dumps(object d)
	{
		if (d is SerForm f) {
			StrMake s = new();
			foreach (var (a, want, heads, clo) in forms[f.index].Is)
				_ = s - '\n' + want + "_ " + a + "  " + Dumps((KeySet(heads), s)) + "  :" + clo;
			return s;
		}
		return SynGram<K, N>.Dumps(d);
	}

	public void Dumper(object d)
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
				env.WriteLine(Dumps(KeySet(keys)));
				using var _ = EnvWriter.Indent("\t\t");
				foreach (var a in c.redus)
					env.WriteLine($"{(go.Is(a) ? "REDU" : "redu")} {a}  {alts[a]}");
				foreach (var a in c.shifts)
					env.WriteLine($"{(go.X(out Formx _) ? "SHIFT" : "shift")} {a}  {alts[a]}");
			}
		}
	}
}
