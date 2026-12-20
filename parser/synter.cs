//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// syntax tree
public partial class Synt<N, T, L> : Tree<T> where T : Synt<N, T, L>
{
	public N name;
	public Jot<X<L>> j = Jot<X<L>>.l; // jot of lexs: >=0, jot of error lexs: [on,to] <0
	public sbyte err; // no error: 0, recovered: 1, error: -1, cyclic: -2, lex error: -3
	public object info; // lexi, error info, error synt of recovery ...
}

public class SyntStr : Synt<string, SyntStr, char>
{
}

public sealed partial class SerAlt<N>
{
	public N name;
	public Conx size; // 1 based
	public Conx lex; // save main lex at this index to synt.info, no save: 0
	public Krecx rec; // recovery key ordinal index, no: 0
	public AltSynt synt;
	public N syntName;
	public string label;
}
public sealed partial class SerForm
{
	public Formx index;
	public SerGos<Kord> goKs; // for each key: shift to: form index, reduce: -alt index, error: 0
	public SerGos<Nord> goNs; // for each name: form index, error: 0
	public Altx other; // reduce by other key ordinals
	public string err; // error info
	public Arr<int, (Altx alt, Conx want), X1> recs = []; // { recovery alt index and want ... }
}
public partial struct SerGos<Ord> where Ord : struct, IBinaryInteger<Ord>
{
	public XX<Formx, Altx>[] G; // at ordinal or compact index
	public Ord[] O; // compact: { ordinals ... }, normal: null

	public readonly XX<Formx, Altx> this[Ord o] {
		get => O == null ? int.CreateTruncating(o) is var y && y < G.Length ? G[y] : default
			: O.Length switch {
				1 => O[0] == o ? G[0] : default,
				2 => O[0] == o ? G[0] : O[1] == o ? G[1] : default,
				3 => O[0] == o ? G[0] : O[1] == o ? G[1] : O[2] == o ? G[2] : default,
				4 => O[0] == o ? G[0] : O[1] == o ? G[1] : O[2] == o ? G[2] : O[3] == o ? G[3] : default,
				_ => Array.BinarySearch(O, o) is var z and >= 0 ? G[z] : default
			};
	}
}
/// <summary>(form, <see cref="Synt{N,T,L}.j"/>.on, <see cref="Synt{N,T,L}"/> or null if lex)</summary>
internal class Stack<L, T> : List1<Stax, (SerForm form, X<L> ton, T synt)>
{
	internal Func<Altx, Krecx> altRec;
	Arr<Krecx, Arr<int, Stax, X0>, X1> recSs; // { each recovery key: { 0, recovery stack index... } }

	/// <summary>1 based tail</summary>
	public (SerForm form, X<L> ton, T synt) Tail(Conx x) => base.Tail(new(+x));

	internal void Push(SerForm form, X<L> ton, T synt)
	{
		Ad((form, ton, synt));
		if (recSs.any)
			foreach (var a in form.recs)
				recSs[altRec(a.alt)].Ad(to);
	}
	/// <summary>1 based tail</summary>
	internal void Pops(Stax? on = null, Conx? tail = null)
	{
		var o = on ?? (via - (Stax)(+tail ?? 1));
		Drop((o, to));
		foreach (var (ss, x) in recSs.Each()) {
			var y = ss.to; for (; o <= ss[y]; y--) ;
			recSs[x].Drop((y + 1, ss.to));
		}
	}
	internal Arr<Krecx, Arr<int, Stax, X0>, X1> RecStax(Krecx krecSize)
	{
		if (recSs.any || krecSize == 0) return recSs;
		recSs = new(krecSize);
		foreach (var (_, x) in recSs.Each())
			recSs[x] = new(+size + 1, (0, 0));
		foreach (var ((f, _, _), x) in Each())
			foreach (var a in f.recs)
				recSs[altRec(a.alt)].Ad(x);
		return recSs;
	}
	public override Stack<L, T> Clear() { base.Clear(); recSs = []; return this; }
}

// syntax parser
public class Synter<K, N, T, Ler> : Synter<K, Lexi<K>, N, T, Ler>
	where K : struct where T : Synt<N, T, Lexi<K>>, new() where Ler : Lexers<Lexi<K>>
{
	public Synter(Func<Ler, Kord> keyOrd, Func<N, Nord> nameOrd, SynterNew<N> New)
		: base(keyOrd, nameOrd, New) { }
}

public class SynterStr : Synter<char, char, string, SyntStr, Lexers<char>>
{
	public SynterStr(Func<string, Nord> nameOrd, SynterNew<string> New)
		: base(ler => ler.Current, nameOrd, New) { }
}

public record struct SynterNew<N>
	(Arr<Altx, SerAlt<N>, X1> alts, Arr<Formx, SerForm, X1> forms, Arr<Krecx, Kord, X1> recKs);

// syntax parser using LR algorithm
// K for lexical key i.e lexeme, L for lexical token
// N for syntax name i.e synteme, T for syntax tree
public partial class Synter<K, L, N, T, Ler> : IDisposable
	where K : struct where T : Synt<N, T, L>, new() where Ler : Lexers<L>
{
	readonly Arr<Altx, SerAlt<N>, X1> alts; // reduce [1] by eor: accept
	readonly Arr<Formx, SerForm, X1> forms;
	readonly SerForm init;
	readonly Arr<Krecx, Kord, X1> recKs; // { recovery key ordinal ... }

	protected Func<Ler, Kord> keyOrd; // ordinal from 1, default for eor: 0
	protected Func<N, Nord> nameOrd; // ordinal from 1

	public Ler ler;
	public bool recover = false; // whether recover errors
	public bool synt = true; // make synt tree by default, always make recovery synt

	public Synter(Func<Ler, Kord> keyOrd, Func<N, Nord> nameOrd, SynterNew<N> New)
	{
		this.keyOrd = keyOrd; this.nameOrd = nameOrd;
		alts = New.alts; forms = New.forms; recKs = New.recKs;
		if (alts.nil || alts.via > 32767)
			throw new($"{nameof(alts)} size {alts.size}");
		if (forms.nil || forms.via > 32767)
			throw new($"{nameof(forms)} size {forms.size}");
		stack = new() { altRec = a => alts[a].rec };
		init = forms[Formx.l];
		foreach (var (f, fx) in forms.Each())
			f.index = fx;
		InitDump();
	}

	public virtual Synter<K, L, N, T, Ler> Use(Ler ler) { this.ler = ler; return this; }
	public virtual void Dispose() => ler.Dispose();

	readonly Stack<L, T> stack;

	// accept or reject, no synt no error info no recovery
	public virtual bool Check()
	{
		stack.Clear();
		stack.Push(init, default, null);
	Read:
		(Stax min, int loop) stuck = (stack.to, 0);
		var key = ler.MoveNext() ? keyOrd(ler) : default;
	Loop:
		var form = stack.tail.form;
		var go = form.goKs[key];
		if (go.X(out Formx shift)) { // shift
			stack.Push(forms[shift], default, null);
			goto Read;
		}
		else if (go.X(out Altx reduce)) { // reduce
			var alt = alts[reduce];
			stack.Pops(tail: alt.size);
			form = stack.tail.form;
			go = form.goNs[nameOrd(alt.name)];
			if (go.X(out shift)) {
				stack.Push(forms[shift], default, null);
				if (stack.to < stuck.min) (stuck.min, stuck.loop) = (stack.to, 1);
				else if (++stuck.loop >= 100) goto Reject; // stack stuck without shift
				goto Loop;
			}
			else if (key == default) {
				stack.Clear();
				return true; // reduce alts[1] by eor, accept
			} // reduce alts[0] by others, reject
		} // error
	Reject:
		stack.Clear();
		return false;
	}

	// make synt tree followed by errors
	public virtual T Parse()
	{
		var errs = new T { err = -1, info = 0 };
		stack.Clear();
		stack.Push(init, X<L>.Z, null);
	Read:
		(Stax min, int loop) stuck = (stack.to, 0);
		var key = ler.MoveNext() ? keyOrd(ler) : default;
	Loop:
		var form = stack.tail.form;
		var go = form.goKs[key];
		if (go.X(out Formx shift)) { // shift
			stack.Push(forms[shift], ler.to, null);
			goto Read;
		}
		(sbyte err, Conx conz, T info) redu = default;
	Reduce:
		T synt;
		if (go.X(out Altx reduce)) { // reduce
			(var name, var ton, synt) = Reduce(reduce, key, ref redu);
			form = stack.tail.form;
			go = form.goNs[name];
			if (go.X(out shift)) {
				stack.Push(forms[shift], ton, synt);
				if (stack.to < stuck.min) (stuck.min, stuck.loop) = (stack.to, 1);
				else if (++stuck.loop >= 100) goto Cyclic; // stack stuck without shift
				goto Loop;
			}
			else if (key == default) {
				stack.Clear();
				return (synt ?? new()).Append(errs.head?.up); // reduce alts[1] by eor, accept
			} // reduce alts[1] by others, error
		}
		// error: other, recover, accept, reject
		redu = Error(form, ref key, ref go, errs);
		if (redu.err >= 0)
			goto Reduce;
		stack.Clear();
		errs.j.to = ler.to;
		return errs; // reject
	Cyclic:
		stack.Clear();
		(synt ??= new()).err = -2;
		synt.info = "maybe infinite loop due to cyclic grammar or recovery";
		errs.j.to = ler.to;
		return errs.Add(synt);
	}

	(Nord name, X<L> ton, T synt) Reduce(Altx ax, Kord key, ref (sbyte err, Conx conz, T info) redu)
	{
		var alt = alts[ax];
		if (redu.err == 0)
			redu.conz = alt.size;
		var ton = redu.conz > 0 ? stack.Tail(redu.conz).ton : stack.tail.ton + 1;
		if (redu.err > 0 && redu.info is T e && ton > e.j.on)
			ton = e.j.on; // recovery synt start
		bool make = alt.synt >= AltSynt.make || alt.synt == AltSynt.ser && this.synt;
		T synt = make || redu.err > 0 ? new() { // for omitted recovery synt, append it
			name = alt.syntName, j = (ton, ler.to + (key != default ? -1 : 0)),
			err = redu.err, info = redu.info,
			dump = dump >= 3 ? alt : alt.label,
		} : null;
		for (var x = redu.conz; x >= 1; x--) { // backward
			var sr = stack.Tail(redu.conz + 1 - x);
			if (sr.synt is T t)
				if (!make // flatten synts
					|| alt.synt == AltSynt.left && x == 1) // lift first synt as prev
					synt = t.Append(synt); // maybe slow if deep left recursive
				else if (alt.synt == AltSynt.right && x == redu.conz) // lift last synt as next
					synt.Append(t);
				else
					synt.HeadAdd(t);
			else if (make && x == alt.lex)
				synt.info ??= ler.Lexs[sr.ton];
		}
		stack.Pops(tail: redu.conz);
		return (nameOrd(alt.name), ton, synt);
	}

	(sbyte err, Conx conz, T info) Error(SerForm form, ref Kord key, ref XX<Formx, Altx> go, T errs)
	{
		(Stax sx, Altx a, Conx want) rec = (Stax.Z, Altx.Z, Conx.Z);
		if (go.no && form.other.yes) // reduce by other key ordinals
			if (!recover || stack.tail.form.recs.nil) {
				go = form.other;
				return (0, Conx.Z, null);
			}
		T e = new() {
			j = (ler.to + (key != default ? 0 : 1), ler.to), err = -1,
			info = (int)errs.info == 100 ? "more than 100 errors ..."
				: form.err ?? (go.X(out Altx _) ? SerMaker<K, N>.ErrEor : "unknown error"),
		};
		if ((int)errs.info <= 100)
			errs.Add(e).info = (int)errs.info + 1;
		// recovery disabled
		if (!recover)
			return (-1, Conx.Z, null);
		// want a recovery key right now, fake it
		if (key != default) {
			rec = Fake(key, Krecx.Z, stack.to);
			if (rec.sx > 0) {
				go = rec.a;
				e.j.via = e.j.on;
				return (1, rec.want - 1, e); // recover
			}
		}
		// recovery stack
		var recSs = stack.RecStax(recKs.size);
		// read until one recovery key and shift it
		for (; rec.sx.no; key = ler.MoveNext() ? keyOrd(ler) : default)
			// not found, fake it
			if (key == default) {
				var sx = Stax.l;
				foreach (var (ss, kx) in recSs.Each())
					if (ss.tail >= sx && Fake(key, kx, ss.tail) is var r && r.sx > 0)
						if (r.sx > sx || r.want > rec.want)
							sx = (rec = r).sx; // latest recovery stack and most want
				if (rec.sx.no)
					return (-1, Conx.Z, null); // can not recover, reject
			}
			else if (recKs.BinFind(key, out Krecx kx) && recSs[kx].tail is var sx && sx > 0)
				foreach (var (a, want) in stack[sx].form.recs)
					if (alts[(rec = (sx, a, want)).a].rec == kx) // latest alt due to reversed index
						break;
		// recover
		stack.Pops(rec.sx + 1);
		go = rec.a;
		e.name = alts[rec.a].name;
		return (1, rec.want - 1, e);
	}

	(Stax sx, Altx a, Conx want) Fake(Kord key, Krecx kx, Stax sx)
	{
		if (key != default)
			foreach (var (a, want) in stack[sx].form.recs)
				if (alts[a].lex.yes && want > 1 && want == alts[a].size) // final key
					return (sx, a, want);
		if (key == default)
			foreach (var (a, want) in stack[sx].form.recs)
				if ((kx.no || alts[a].rec == kx) && (want > 1 || sx < stack.to))
					return (sx, a, want);
		return (Stax.Z, Altx.Z, Conx.Z);
	}
}

public partial struct SerGos<Ord>
{
	public readonly IEnumerable<(XX<Formx, Altx> x, Ord ord)> Full()
	{
		for (var x = 0; x < G.Length; x++)
			yield return (G[x], O?[x] ?? Ord.CreateTruncating(x));
	}
	public readonly IEnumerable<(XX<Formx, Altx> x, Ord ord)> Yes()
	{
		foreach (var o in Full()) if (o.x.yes) yield return o;
	}

	public static SerGos<Ord> Compact<X, On>
		(Arr<X, XX<Formx, Altx>, On> gos, Arr<X, Ord, On> ords, int compact = 50)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X> where On : Const
	{ // TODO better compact
		SerGos<Ord> S = new();
		int max = int.CreateTruncating(ords.tail), z;
		if (max < compact || (z = gos.Count(g => g.yes)) >= max >>> 3) {
			S.G = new XX<Formx, Altx>[max + 1];
			foreach (var (g, x) in gos.Each())
				S.G[int.CreateTruncating(ords[x])] = g;
		}
		else {
			(S.G, S.O) = (new XX<Formx, Altx>[z], new Ord[z]);
			int I = 0;
			foreach (var (g, x) in gos.Each())
				if (g.yes)
					(S.G[I], S.O[I++]) = (g, ords[x]);
		}
		return S;
	}
}
