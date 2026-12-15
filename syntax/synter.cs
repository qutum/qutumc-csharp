//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.syntax;

public class Synt : Synt<N, Synt, Lexi<K>>
{
}

public sealed partial class Synter : Synter<K, N, Synt, Lexier>
{
	static Synter()
	{
		// make
		var m = new SerMaker<K, N>(Grammer, Util.Ordin, NameOrd);
		New = m.Make(out var _);
#if DEBUG
		mer = m;
#endif
	}

	static readonly Func<N, Nord> NameOrd = n => (Nord)n;
	static readonly SynterNew<N> New;
	static readonly SerMaker<K, N> mer;

	public Synter() : base(Lexier.Ordin, NameOrd, New)
	{
		recover = true;
		synt = false;
	}

	public override Synter Begin(Lexier ler) => (Synter)base.Begin(ler);

	public override Synt Parse()
	{
		ler.blanks = null;
		var t = base.Parse();
		// add error lexis
		var errs = new Synt { err = -3, info = ler.errs.size };
		foreach (var (err, x) in ler.errs.Each())
			errs.Add(new() {
				j = (new(~x), new(~(x + 1))), err = -3, info = err.key, dump = err.ToString()
			});
		return t.Append(errs.head?.up);
	}
}

internal static partial class Util2
{
	public static SynGram<K, N> GroupEach(this SynGram<K, N> gram, K group)
	{
		foreach (var k in group.GroupEach(true))
			if (k.IsKind() || k.IsSingle())
				_ = gram[k];
		return gram;
	}
}
