//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.baser;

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

public partial class IDE
{
	[DebuggerDisplay("{d,nq}")]
	public struct S
	{
		[DebuggerBrowsable(DebuggerBrowsableState.Never)]
		public string d;
		public override readonly string ToString() => d;
		public static implicit operator string(S d) => d.d;
		public static explicit operator S(string d) => new() { d = d };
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
