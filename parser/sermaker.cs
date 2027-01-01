//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// syntax grammar
public partial class SynGram<K, N>
{
	public readonly List1<int, Prod> prods = [];
	public class Prod : List1<int, Alt>
	{
		public N name;
		public string label;
		public bool labeled;
	}
	public partial class Alt : List1<Conx, Con>
	{
		internal Altx index; // index from 1 in whole grammar
		public N name;
		public Conx lex = Conx.Z; // save main lex at this index to synt.info, no save: 0
		public EX<AltClash, Altx> clash = AltClash.reject; // reject: -1, left: -2, right: -3
														   // solve and index as same as latest one: actual alt index
		public bool rec; // whether recover this alt for error, after main lex if any
		public AltSynt synt = AltSynt.ser;
		public N asName; // as name: not default, same as name: default
		public string label;
	}
	public readonly struct Con
	{
		public readonly XX<Kordx, Nordx> x;
		public readonly K k;
		public readonly N n;
		public readonly bool K(out Kordx kx) => x.X(out kx);
		public readonly bool N(out Nordx nx) => x.X(out nx);
		public readonly bool K(out Kordx kx, out Nordx nx) => x.X(out kx, out nx);
		public readonly bool N(out Nordx nx, out Kordx kx) => x.X(out nx, out kx);

		public Con(Kordx x, K k) => (this.x, this.k) = (x, k);
		public Con(Nordx x, N n) => (this.x, this.n) = (x, n);
	}

	public SynGram<K, N> n(N name, string label = null, bool labeled = true)
	{
		prods.Ad(new() { name = name, label = label, labeled = labeled }); return this;
	}

	// K : lexic key, N : syntax name, .. : latest is main lex
	public SynGram<K, N> this[params ReadOnlySpan<object> cons] {
		get {
			var p = prods.tail;
			Alt a = new() { name = p.name, label = p.labeled ? p.label : null };
			p.Ad(a);
			foreach (var c in cons)
				if (c is Range)
					a.lex = a.lex.no ? a.to : throw new($"{p.name}.{p.size} lex {a.lex}");
				else if (c is K k)
					a.Ad(new(Kordx.l, k));
				else if (c is N n)
					a.Ad(new(Nordx.l, n));
				else
					throw new($"wrong altern content {c?.GetType()}");
			return this;
		}
	}
	public SynGram<K, N> clash { get { prods.tail.tail.clash = AltClash.left; return this; } }
	public SynGram<K, N> clashRight { get { prods.tail.tail.clash = AltClash.right; return this; } }
	public SynGram<K, N> clashPrev { get { prods.tail.tail.clash = Altx.Z; return this; } }
	public SynGram<K, N> synt { get { prods.tail.tail.synt = AltSynt.make; return this; } }
	public SynGram<K, N> syntLeft { get { prods.tail.tail.synt = AltSynt.left; return this; } }
	public SynGram<K, N> syntRight { get { prods.tail.tail.synt = AltSynt.right; return this; } }
	public SynGram<K, N> syntOmit { get { prods.tail.tail.synt = AltSynt.omit; return this; } }
	public SynGram<K, N> asName(N n) { prods.tail.tail.asName = n; return this; }
	public SynGram<K, N> recover { get { prods.tail.tail.rec = true; return this; } }
	public SynGram<K, N> label(string l) { prods.tail.tail.label = l.ToString(); return this; }
	public SynGram<K, N> labelNo { get { prods.tail.tail.label = null; return this; } }
	public SynGram<K, N> labelYes { get { prods.tail.tail.label = prods.tail.label; return this; } }
	// for sourcecode format
	public SynGram<K, N> _ => this;
	public SynGram<K, N> __ => this;
	public SynGram<K, N> ___ => this;
	public SynGram<K, N> ____ => this;
}

// syntax parser maker
// K for lexical key i.e lexeme
// N for syntax name i.e synteme
public partial class SerMaker<K, N>
{
	readonly Func<K, Kord> keyOrd; // ordinal from 1, default for eor: 0
	readonly Func<N, Nord> nameOrd; // ordinal from 1
	readonly Arr<Kordx, Kord, X1> keyOs; // { key ordinal... }
	readonly Arr<Nordx, Nord, X1> nameOs; // { name ordinal... }
	readonly Arr<Kordx, K, X1> keys; // at key ordinal index
	readonly Arr<Nordx, N, X1> names; // at name ordinal index
	private Kordx Key(K k) => keyOs.BinFind(keyOrd(k));
	private Nordx Name(N n) => nameOs.BinFind(nameOrd(n));

	readonly Arr<Nordx, SynGram<K, N>.Prod, X1> prods;
	readonly Arr<Altx, SynGram<K, N>.Alt, X1> alts;
	readonly Arr<Nordx, (bool empty, KordxS first), X1> firsts;
	readonly Arr<Altx, Arr<Conx, (bool empty, KordxS first), X1>, X1> firstAs; // at alt index and want
	readonly Arr<Krecx, Kord, X1> recKs; // { recovery key ordinal ... }
	private Krecx KeyRec(K k) => recKs.BinFind(keyOrd(k));

	// phase 1: find first keys of each name and each alt want
	public void Firsts()
	{
		if (firstAs.head.any)
			return;
		for (bool loop = true; !(loop = !loop);)
			foreach (var (p, nx) in prods.Each()) {
				var nf = firsts[nx].first.Use(keys.via);
				foreach (var a in p) {
					foreach (var c in a) {
						var (ce, cf) = c.K(out var ckx, out var cnx) ? (false, KordxS.One(keys.via, ckx))
							: firsts[cnx];
						loop |= nf.Or(cf);
						if (!ce)
							goto A;
					}
					_ = firsts[nx].empty || (loop = firsts[nx].empty = true);
				A:;
				}
			}
		foreach (var (_, x) in firstAs.Each()) {
			var a = alts[x];
			var fs = firstAs[x] = new(a.size + 1);
			fs.Span.Fill((default, new()));
			fs.tail.empty = true;
			for (var want = a.to; want > 1; want--)
				if (a[want].K(out var kx, out var nx))
					fs[want] = (false, KordxS.One(keys.via, kx));
				else {
					var (e, f) = firsts[nx];
					fs[want] = !e ? (e, f) : (fs[want + 1].empty, f.NewOr(fs[want + 1].first));
				}
		}
	}
	public (bool empty, IEnumerable<K> first) First(N name)
	{
		var (e, f) = firsts[Name(name)];
		return (e, KeySet(f));
	}
	public IEnumerable<K> KeySet(KordxS s) => s.Select(kx => keys[kx]);

	class Items : List1<Itemx, (
		SynGram<K, N>.Alt alt,
		Conx want,
		KordxS heads, // lookaheads including eor
		int clo
		)>
	{
	}
	[System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0079:Remove unnecessary suppression")]
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2231:Overload operator equals")]
	public struct Clash()
	{
		internal Formx shift; // shift to form index if shifts not null
		public AltxS redus = new(); // alt index, no reduce: null
		public AltxS shifts = new(); // alt index, no shift: null
		public override readonly int GetHashCode() =>
			HashCode.Combine(redus.GetHashCode(), shifts.GetHashCode());
		public override readonly bool Equals(object o) =>
			o is Clash c && redus.Same(c.redus) && shifts.Same(c.shifts);
	}
	struct Form
	{
		internal Formx index;
		internal Items Is;
		internal Arr<Kordx, Clash, X1> clashs; // at key ordinal index
		internal Arr<Kordx, XX<Formx, Altx>, X1> goKs; // solved, at key ordinal index, error: -1
		internal Arr<Nordx, XX<Formx, Altx>, X1> goNs; // form index, at name ordinal index, error: -1
	}

	readonly List1<Formx, Form> forms = []; // may add inside foreach
	readonly Dictionary<(SynGram<K, N>.Alt a, Conx want), Itemx> addItems = [];
	Arr<int, Itemx, X1> addHeads = [];
	readonly Dictionary<SynGram<K, N>.Con, Formx> addGos = [];

	/// <returns>to add head</returns>
	Itemx AddItem(Items Is, SynGram<K, N>.Alt alt, Conx want, KordxS heads1, KordxS heads2, int clo)
	{
		if (addItems.TryGetValue((alt, want), out var x)) {
			var head = Is[x].heads.Or(heads1) | Is[x].heads.Or(heads2);
			return head && firstAs[alt.index][want + 1].empty ? x : Itemx.Z;
		}
		Is.Ad((alt, want, heads1.NewOr(heads2), clo));
		addItems[(alt, want)] = Is.to;
		return Itemx.Z;
	}
	Formx AddForm(Items Is)
	{
		foreach (var f in forms)
			if (f.Is.via == Is.via) {
				foreach (var (fi, i) in f.Is.Zip(Is))
					if (fi.alt != i.alt || fi.want != i.want || !fi.heads.Same(i.heads))
						goto Diff;
				return f.index;
			Diff:;
			}
		var F = new Form {
			index = forms.via, Is = Is, clashs = new(keys.size),
			goNs = new(names.size), goKs = new(keys.size),
		};
		F.clashs.Span.Fill(new());
		forms.Ad(F);
		return F.index;
	}

	// make a whole items
	Items Closure(Items Is)
	{
		void Item(Itemx x)
		{
			var (a, want, heads, clo) = Is[x];
			if (want > a.to || a[want].K(out _, out var nx))
				return;
			var (e, f) = firstAs[a.index][want + 1];
			foreach (var A in prods[nx])
				if (AddItem(Is, A, Conx.l, f, e ? heads : new(), clo + 1) is var y && y > Itemx.Z)
					addHeads.Ad(y);
		}
		for (var x = Itemx.l; x <= Is.to + addHeads.to; x++)
			Item(x <= Is.to ? x : addHeads[+x - +Is.to]); // both grow
		addItems.Clear(); addHeads.Clear();
		return Is;
	}

	// make shifting or pushing between forms
	void ShiftPush(Form f)
	{
		foreach (var (a, want, _, _) in f.Is) {
			if (want > a.to)
				continue;
			if (!addGos.TryGetValue(a[want], out var go)) {
				Items js = [];
				foreach (var (A, W, heads, _) in f.Is) {
					if (W < A.via && A[W].Equals(a[want]))
						AddItem(js, A, W + 1, heads, new(), 1);
				}
				addGos.Add(a[want], go = AddForm(Closure(js)));
			}
			if (a[want].N(out var nx, out var kx))
				f.goNs[nx] = go;
			else {
				f.clashs[kx].shift = go;
				f.clashs[kx].shifts.Use(alts.via).Yes(a.index);
			}
		}
		addGos.Clear();
	}

	// phase 2: make all transition forms
	public void Forms()
	{
		if (forms.any)
			return;
		Items init = [];
		AddItem(init, alts.head, Conx.l, KordxS.One(keys.via, Kordx.l), new(), 1);
		AddForm(Closure(init));
		foreach (var (f, x) in forms.Each()) {
			if (x >= 32767) throw new("too many forms");
			ShiftPush(f);
		}
		foreach (var f in forms)
			foreach (var (a, want, heads, _) in f.Is)
				if (want > a.to) // alt could be reduced
					foreach (var head in heads)
						f.clashs[head].redus.Use(alts.via).Yes(a.index);
		if (dumper)
			Dumper(forms);
	}

	// phase 3: find clashes and solve them
	// left: shift or reduce the latest index alt, reduce the same index (left associative)
	// right: shift or reduce the latest index alt, shift the same index (right associative)
	// all clashing alts not be rejected
	public Dictionary<Clash, (KordxS keys, XX<Formx, Altx> go)> Clashs(bool detail = true)
	{
		Dictionary<Clash, (KordxS keys, XX<Formx, Altx> go)> clashs = [];
		foreach (var f in forms)
			foreach (var (c, kx) in f.clashs.Each())
				// shift without clash
				if (c.redus.nil) {
					if (c.shifts.any)
						f.goKs[kx] = c.shift;
				} // reduce without clash
				else if (c.shifts.nil && c.redus.Max() is Altx r && r == c.redus.Min()) // one redu
					f.goKs[kx] = r;
				// already solved
				else if (clashs.TryGetValue(c, out var ok)) {
					f.goKs[kx] = ok.go;
					ok.keys.Yes(kx);
				}
				// try to solve
				else {
					XX<Formx, Altx> go = default;
					if (c.redus.All(a => !alts[a].clash.Is(AltClash.reject))) {
						Altx A(Altx a) => alts[a].clash.X(out var x) ? x : a;
						r = c.redus.Max(); var ra = A(r);
						if (c.shifts.nil)
							go = ra; // reduce
						else {
							Altx ia = A(c.shifts.Max()); var ic = alts[ia].clash;
							if (!ic.Is(AltClash.reject))
								if (ia > ra || ia == ra && ic.Is(AltClash.right))
									go = c.shift; // shift
								else
									go = r; // reduce
						}
					}
					f.goKs[kx] = go;
					clashs[c] = (KordxS.One(keys.via, kx), go);
				}
		// solved
		var solvez = 0;
		if (!detail)
			foreach (var (c, (_, go)) in clashs)
				if (go.yes && clashs.Remove(c))
					solvez++;
		if (dumper)
			Dumper((clashs, detail, solvez));
		return clashs.Count > 0 ? clashs : null;
	}

	// phase all and final: make all data for synter
	public SynterNew<N> Make(out Dictionary<Clash, (KordxS keys, XX<Formx, Altx> go)> clashs)
	{
		Firsts();
		Forms();
		clashs = Clashs(false);
		if (clashs != null)
			throw new("can not make synter due to clashes");
		// synter alts
		Arr<Altx, SerAlt<N>, X1> As = new(alts.size);
		foreach (var (a, ax) in alts.Each())
			As[ax] = new() {
				name = a.name, size = a.size, lex = a.lex,
#pragma warning disable CS8974 // Converting method group to non-delegate type
				synt = a.synt, label = a.label, dump = a.ToString,
				syntName = EqualityComparer<N>.Default.Equals(a.asName, default) ? a.name : a.asName,
				// final key index in recovery keys
				rec = a.rec ? KeyRec(a.tail.k) : Krecx.Z,
			};
		// synter forms
		Arr<Formx, SerForm, X1> Fs = new(forms.size);
		foreach (var f in forms) {
			var F = Fs[f.index] = new();
			F.goKs = SerGos<Kord>.Compact(f.goKs, keyOs);
			F.goNs = SerGos<Nord>.Compact(f.goNs, nameOs);
			Error(f, F);
		}
		return new(As, Fs, recKs);
	}

	public static int ErrZ = 2; // etc excluded
	public static string Err = "{0} wants {1}", ErrMore = " and\n", ErrEtc = " ...";
	public static string ErrEor = "want end of read";

	// make error and recovery
	void Error(Form f, SerForm F)
	{
		bool accept = false;
		Altx other = alts.via;
		foreach (var (x, _) in F.goKs.Full())
			if (x.X(out Altx o) && o < other)
				other = o;
		if (other < alts.via)
			if (other == Altx.l)
				accept = true;
			else // for error and recovery, form with any reduce will always reduce on error keys
				F.other = other;

		// recover alts
		foreach (var (a, want, _, _) in f.Is)
			if (a.rec && want > a.lex && want <= a.to) // usually useless before main lex
				F.recs.Ad((a.index, want));
		F.recs.Span.Sort(); F.recs.Span.Reverse(); // reduce the latest alt of same recovery key

		// error infos
		Arr<int, (bool label, int clo, Conx bias, Altx ax, SynGram<K, N>.Con), X1> ws = [];
		foreach (var (a, want, _, c) in f.Is)
			if (want <= a.to && want != a.lex) // main lex is usually for distinct alts of same name
				ws.Ad((a.label != null, -c,
					want + want - 1 - a.via, // (want-0.5 - a.via/2) * 2
					a.index, a[want]));
		ws.Span.Sort();
		// only few infos, reverse
		Arr<int, (string a, string b, (string pre, int clo, Conx bias, Altx ax) c), X1> es = [];
		bool label = false, debug = Err.Contains("{2}");
		int cloMax = int.MinValue;
		foreach (var (_, x) in ws.Each()) {
			var (lab, clo, bias, ax, con) = ws.Tail(x);
			if (lab != (label |= lab)) continue;
			if (clo < (cloMax = int.Max(cloMax, clo))) continue;
			// label or name wants name or key, no duplicate
			var e = (alts[ax].label ?? prods[Name(alts[ax].name)].label ?? alts[ax].name.ToString(),
				con.K(out _, out var nx) ? Dumps(con) : prods[nx].label ?? con.n.ToString(),
				debug ? (lab ? "l" : "", clo, bias, ax) : default);
			if (es.Span.IndexOf(e) < 0)
				es.Ad(e);
			if (es.size > ErrZ) break;
		}
		Str err = new();
		foreach (var (e, x) in es.Each())
			_ = x > ErrZ ? err + ErrEtc : err - ErrMore + err.F(Err, e.a, e.b, e.c);
		if (err.size > 0)
			F.err = err;
		else if (accept)
			F.err = ErrEor;
	}

	// phase init: get grammar
	public SerMaker(SynGram<K, N> gram, Func<K, Kord> keyOrd, Func<N, Nord> nameOrd, bool dumper = true)
	{
		this.keyOrd = keyOrd; this.nameOrd = nameOrd; this.dumper = dumper;
		// names
		SortedDictionary<Nord, N> ns = [];
		foreach (var p in gram.prods)
			if (!ns.TryAdd(nameOrd(p.name), p.name) && !ns[nameOrd(p.name)].Equals(p.name))
				throw new($"duplicate ordinal of {ns[nameOrd(p.name)]} and {p.name}");
		nameOs = new(ns.Keys);
		names = new(ns.Values);
		if (nameOs.head == default)
			throw new($"default name ordinal");
		var accept = gram.prods.head.name;

		SortedDictionary<Kord, K> ks = new() { [keyOrd(default)] = default };
		SortedSet<Kord> recs = [];
		// prods
		prods = new(names.size);
		foreach (var p in gram.prods)
			prods[Name(p.name)] ??= p;
		// alts
		alts = new((Altx)gram.prods.Sum(p => p.size));
		if (alts.nil || alts.via > 32767)
			throw new($"total {alts.size} alterns");
		var ax = Altx.l; Kord ko;
		foreach (var p in gram.prods) {
			var np = prods[Name(p.name)];
			foreach (var (a, pax) in p.Each()) {
				// content
				if (a.size > 30)
					throw new($"{p.name}.{pax} size {a.size}");
				if (a.nil && ax == 1)
					throw new($"initial {p.name}.{pax} emppty");
				foreach (var c in a)
					if (c.K(out _)) {
						if ((ko = keyOrd(c.k)) == default)
							throw new($"end of read in {p.name}.{pax}");
						else if (!ks.TryGetValue(ko, out var kk))
							ks[ko] = c.k;
						else if (!c.k.Equals(kk))
							throw new($"{p.name}.{pax} lexic key {c.k} confused with {kk}");
					}
					else if (accept.Equals(c.n))
						throw new($"initial name {accept} in {p.name}.{pax} ");
					else try { Name(c.n); }
						catch { throw new($"name {c} in {p.name}.{pax} not found"); }
				// clash
				if (a.clash.X(out _)) {
					if (ax == 1 || alts[ax - 1].clash.Is(AltClash.reject))
						throw new($"{p.name}.{pax} no latest clash");
					a.clash = alts[ax - 1].clash.X(out var x) ? x : ax - 1;
				}
				// recover
				if (a.rec && ax == 1)
					throw new($"initial {p.name}.{pax} recovery");
				if (a.rec)
					if (a.any && a.tail.K(out _))
						recs.Add(keyOrd(a.tail.k));
					else
						throw new($"{p.name}.{pax} no final lexic key");
				// synt
				if (a.synt == AltSynt.left && (a.nil || a.head.K(out _)))
					throw new($"{p.name}.{pax} leftmost not name");
				if (a.synt == AltSynt.right && (a.nil || a.tail.K(out _)))
					throw new($"{p.name}.{pax} rightmost not name");
				alts[a.index = ax++] = a;
				if (np != p)
					np.Ad(a); // append alterns to same name production
			}
		}
		if (prods[Name(accept)].size > 1)
			throw new($"multiple alterns of initial name {accept}");

		// keys
		if (keyOrd(default) != default)
			throw new($"default key ordinal {keyOrd(default)}");
		keyOs = new(ks.Keys);
		keys = new(ks.Values);
		if (recs.Count > 10)
			throw new($"recovery keys size {recs.Count}");
		recKs = new(recs);
		// others
		foreach (var a in alts)
			foreach (var (c, x) in a.Each())
				a[x] = c.K(out _) ? new(Key(c.k), c.k) : new(Name(c.n), c.n);
		(firsts = new(names.size)).Span.Fill((default, new()));
		(firstAs = new(alts.size)).Span.Fill(new());
	}
}
