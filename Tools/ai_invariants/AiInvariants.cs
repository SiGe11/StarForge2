// AiInvariants.cs -- backlog 80: a Roslyn analyzer that flags code breaking the AI invariants (root CLAUDE.md):
// outside the Mech's mind the AI sees enemy units only through GameWorld.Sees, ground only through
// Visible/VisibleCell, and gives every order through the public GameWorld.Cmd*, paid from its ActionBudget.
// Built and passed to csc by Tools/offline_compile.py (never by the Editor); it reports warnings only, and
// offline_compile.py weighs them against ai_invariants.txt (the member table, exemptions and allowed sites)
// and decides what fails. Syntax plus symbols, no data flow: what it cannot follow is listed in the table.
//
// Rules (each diagnostic's message is "RULE|Assets/path.cs|Type.Member|detail"):
//   SFAI1  a GameWorld member the table does not class, or an own-team member asked for another team
//   SFAI2  a unit source (units, Plans, UnitsNear, ...) used other than as a loop whose variable is filtered to
//          its own side or to Sees/Reactable/Visible before anything is decided from it
//   SFAI3  a GameWorld.Cmd* call with no Pay/Budget.Spend guard that leaves on failure before it in its method
//   SFAI4  a write to (or mutating call on) state of a StarForge.World/StarForge.Sim type: orders only via Cmd*
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace StarForge.Checks
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class AiInvariants : DiagnosticAnalyzer
    {
        static DiagnosticDescriptor D(string id, string title) =>
            new DiagnosticDescriptor(id, title, "{0}", "StarForge.AI", DiagnosticSeverity.Warning, true);

        static readonly DiagnosticDescriptor R0 = D("SFAI0", "AI invariants: table problem");
        static readonly DiagnosticDescriptor R1 = D("SFAI1", "AI invariants: GameWorld member not classed or not own team");
        static readonly DiagnosticDescriptor R2 = D("SFAI2", "AI invariants: unit source not filtered to own side or Sees");
        static readonly DiagnosticDescriptor R3 = D("SFAI3", "AI invariants: Cmd* not paid from the ActionBudget");
        static readonly DiagnosticDescriptor R4 = D("SFAI4", "AI invariants: world state written outside Cmd*");
        // Proof it ran: how many scoped types it walked (offline_compile.py reads a missing one as NOT RUN).
        static readonly DiagnosticDescriptor R9 = new DiagnosticDescriptor("SFAI9", "AI invariants: ran", "{0}", "StarForge.AI",
            DiagnosticSeverity.Warning, true, customTags: WellKnownDiagnosticTags.CompilationEnd);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(R0, R1, R2, R3, R4, R9);

        const string TableName = "ai_invariants.txt";
        const string WorldType = "StarForge.World.GameWorld";

        sealed class Table
        {
            public string scope = "StarForge.AI";
            public readonly HashSet<string> exempt = new HashSet<string>();
            public readonly Dictionary<string, string> world = new Dictionary<string, string>();   // member -> free|own|source
            public readonly HashSet<string> calls = new HashSet<string>();                          // Type.Method allowed though void
            public readonly HashSet<string> sightCalls = new HashSet<string>();                     // a filter that counts as Sees
            public readonly List<string> problems = new List<string>();
        }

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
            {
                var file = start.Options.AdditionalFiles.FirstOrDefault(f => f.Path.EndsWith(TableName, StringComparison.Ordinal));
                if (file == null) return;   // not asked for: inert
                var text = file.GetText(start.CancellationToken);
                var t = Parse(text == null ? "" : text.ToString());
                var gw = start.Compilation.GetTypeByMetadataName(WorldType);
                if (gw == null) return;
                bool told = false;
                int walked = 0;
                start.RegisterCompilationEndAction(end => end.ReportDiagnostic(Diagnostic.Create(R9, Location.None,
                    "SFAI9|-|-|ran: " + System.Threading.Volatile.Read(ref walked) + " type(s) in scope")));
                start.RegisterSemanticModelAction(sm =>
                {
                    if (!told && t.problems.Count > 0)
                    {
                        told = true;
                        foreach (var p in t.problems)
                            sm.ReportDiagnostic(Diagnostic.Create(R0, Location.None, "SFAI0|" + TableName + "|-|" + p));
                    }
                    int n = new Walk(sm, t, gw).Run();
                    System.Threading.Interlocked.Add(ref walked, n);
                });
            });
        }

        static Table Parse(string text)
        {
            var t = new Table();
            int n = 0;
            foreach (var raw in text.Split('\n'))
            {
                n++;
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                switch (w[0])
                {
                    case "scope": t.scope = w[1]; break;
                    case "exempt": t.exempt.Add(w[1]); break;
                    case "free": case "own": case "source": t.world[w[1]] = w[0]; break;
                    case "call": t.calls.Add(w[1]); break;
                    case "sight": t.sightCalls.Add(w[1]); break;
                    case "allow": break;   // offline_compile.py's
                    default: t.problems.Add("line " + n + ": unknown word '" + w[0] + "'"); break;
                }
            }
            return t;
        }

        sealed class Walk
        {
            readonly SemanticModelAnalysisContext ctx;
            readonly SemanticModel model;
            readonly Table t;
            readonly INamedTypeSymbol gw;
            readonly string path;

            public Walk(SemanticModelAnalysisContext ctx, Table t, INamedTypeSymbol gw)
            {
                this.ctx = ctx;
                model = ctx.SemanticModel;
                this.t = t;
                this.gw = gw;
                var p = model.SyntaxTree.FilePath.Replace('\\', '/');
                int i = p.LastIndexOf("/Assets/", StringComparison.Ordinal);
                path = i >= 0 ? p.Substring(i + 1) : p;
            }

            public int Run()
            {
                int walked = 0;
                var root = model.SyntaxTree.GetRoot(ctx.CancellationToken);
                foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    if (type.Parent is TypeDeclarationSyntax) continue;   // nested types are walked with their outer type
                    var sym = model.GetDeclaredSymbol(type, ctx.CancellationToken);
                    if (sym == null || t.exempt.Contains(sym.Name)) continue;
                    var ns = sym.ContainingNamespace?.ToDisplayString() ?? "";
                    if (ns != t.scope && !ns.StartsWith(t.scope + ".", StringComparison.Ordinal)) continue;
                    walked++;
                    foreach (var node in type.DescendantNodes())
                    {
                        switch (node)
                        {
                            case IdentifierNameSyntax id: World(id); break;
                            case AssignmentExpressionSyntax a: Written(a.Left, a); break;
                            case PrefixUnaryExpressionSyntax pu when pu.IsKind(SyntaxKind.PreIncrementExpression) || pu.IsKind(SyntaxKind.PreDecrementExpression):
                                Written(pu.Operand, pu); break;
                            case PostfixUnaryExpressionSyntax po when po.IsKind(SyntaxKind.PostIncrementExpression) || po.IsKind(SyntaxKind.PostDecrementExpression):
                                Written(po.Operand, po); break;
                            case ArgumentSyntax arg when !arg.RefKindKeyword.IsKind(SyntaxKind.None) && !arg.RefKindKeyword.IsKind(SyntaxKind.InKeyword):
                                Written(arg.Expression, arg); break;
                            case InvocationExpressionSyntax inv: Called(inv); break;
                        }
                    }
                }
                return walked;
            }

            void Report(DiagnosticDescriptor r, SyntaxNode at, string detail)
            {
                string msg = r.Id + "|" + path + "|" + MemberOf(at) + "|" + detail.Replace('|', '/').Replace('\n', ' ');
                ctx.ReportDiagnostic(Diagnostic.Create(r, at.GetLocation(), msg));
            }

            static string MemberOf(SyntaxNode n)
            {
                string member = null;
                var types = new List<string>();
                for (var p = n; p != null; p = p.Parent)
                {
                    if (member == null)
                    {
                        switch (p)
                        {
                            case MethodDeclarationSyntax m: member = m.Identifier.Text; break;
                            case ConstructorDeclarationSyntax _: member = ".ctor"; break;
                            case PropertyDeclarationSyntax pr: member = pr.Identifier.Text; break;
                            case IndexerDeclarationSyntax _: member = "this[]"; break;
                            case OperatorDeclarationSyntax op: member = "op_" + op.OperatorToken.Text; break;
                            case EventDeclarationSyntax ev: member = ev.Identifier.Text; break;
                            case VariableDeclaratorSyntax v when p.Parent?.Parent is FieldDeclarationSyntax: member = v.Identifier.Text; break;
                        }
                    }
                    if (p is TypeDeclarationSyntax td) types.Insert(0, td.Identifier.Text);
                }
                return string.Join(".", types) + "." + (member ?? "?");
            }

            // ---- SFAI1/2/3: GameWorld members -------------------------------------------------------------

            void World(IdentifierNameSyntax id)
            {
                if (id.Parent is MemberAccessExpressionSyntax ma0 && ma0.Expression == id) { /* the receiver, not a member */ }
                var s = model.GetSymbolInfo(id, ctx.CancellationToken);
                var sym = s.Symbol ?? s.CandidateSymbols.FirstOrDefault();
                if (sym == null || sym is ITypeSymbol || sym is INamespaceSymbol) return;
                if (sym is IMethodSymbol ms && ms.ReducedFrom != null) sym = ms.ReducedFrom;
                if (!SymbolEqualityComparer.Default.Equals(sym.ContainingType?.OriginalDefinition, gw))
                {
                    // Another type's per-side member, classed in the table as `own Type.Member` (MapInfo.StartPos).
                    if (sym.ContainingType != null && t.world.TryGetValue(sym.ContainingType.Name + "." + sym.Name, out var k2) && k2 == "own")
                        OwnTeam(id, sym.ContainingType.Name + "." + sym.Name);
                    return;
                }
                if (sym is IMethodSymbol m0 && m0.MethodKind == MethodKind.Constructor) return;
                if (id.Parent is NameColonSyntax || id.Parent is NameEqualsSyntax) return;
                string name = sym.Name;
                if (name.StartsWith("Cmd", StringComparison.Ordinal) && sym is IMethodSymbol) { Paid(id); return; }
                if (!t.world.TryGetValue(name, out var kind))
                {
                    Report(R1, id, "GameWorld." + name + " is not in the table (free, own or source)");
                    return;
                }
                if (kind == "own") OwnTeam(id, name);
                else if (kind == "source") Source(id, name);
            }

            /// <summary>The expression a member name stands for: `w.X` (or `X`), with `(...)` when it is called.</summary>
            static ExpressionSyntax Use(IdentifierNameSyntax id)
            {
                ExpressionSyntax e = id;
                if (id.Parent is MemberAccessExpressionSyntax ma && ma.Name == id) e = ma;
                else if (id.Parent is MemberBindingExpressionSyntax mb && mb.Name == id) e = mb;
                if (e.Parent is InvocationExpressionSyntax inv && inv.Expression == e) e = inv;
                return e;
            }

            void OwnTeam(IdentifierNameSyntax id, string name)
            {
                var e = Use(id);
                ArgumentSyntax first = null;
                if (e is InvocationExpressionSyntax inv) first = inv.ArgumentList.Arguments.FirstOrDefault();
                else if (e.Parent is ElementAccessExpressionSyntax ea && ea.Expression == e) first = ea.ArgumentList.Arguments.FirstOrDefault();
                if (first == null || !IsTeam(first.Expression))
                    Report(R1, id, (name.Contains(".") ? "" : "GameWorld.") + name + " asked for " + (first == null ? "every side" : "'" + first.Expression + "'") + ", not its own team");
            }

            /// <summary>The AI's own side: a field or parameter named `team` (a local of that name may hold anything).</summary>
            bool IsTeam(ExpressionSyntax e)
            {
                e = Strip(e);
                ISymbol s = null;
                if (e is IdentifierNameSyntax i && i.Identifier.Text == "team") s = model.GetSymbolInfo(i, ctx.CancellationToken).Symbol;
                else if (e is MemberAccessExpressionSyntax ma && ma.Expression is ThisExpressionSyntax && ma.Name.Identifier.Text == "team")
                    s = model.GetSymbolInfo(ma, ctx.CancellationToken).Symbol;
                return s is IFieldSymbol || s is IParameterSymbol;
            }

            static ExpressionSyntax Strip(ExpressionSyntax e)
            {
                while (e is ParenthesizedExpressionSyntax p) e = p.Expression;
                return e;
            }

            void Source(IdentifierNameSyntax id, string name)
            {
                var e = Use(id);
                // foreach (var x in w.units) ...
                if (e.Parent is ForEachStatementSyntax fe && fe.Expression == e)
                {
                    var v = model.GetDeclaredSymbol(fe, ctx.CancellationToken);
                    if (v != null) Loop(new[] { fe.Statement }, v, name);
                    return;
                }
                // for (...; i < w.units.Count; ...) -- the bound alone
                if (e.Parent is MemberAccessExpressionSyntax cnt && cnt.Expression == e && cnt.Name.Identifier.Text == "Count" &&
                    cnt.Ancestors().OfType<ForStatementSyntax>().Any(f => f.Condition != null && f.Condition.Span.Contains(cnt.Span)))
                    return;
                // var x = w.units[i]; as a statement of a loop body: the rest of that body is the loop's
                if (e.Parent is ElementAccessExpressionSyntax el && el.Expression == e &&
                    el.Parent is EqualsValueClauseSyntax eq && eq.Parent is VariableDeclaratorSyntax vd &&
                    vd.Parent?.Parent is LocalDeclarationStatementSyntax decl && decl.Parent is BlockSyntax body &&
                    body.Parent is ForStatementSyntax)
                {
                    var v = model.GetDeclaredSymbol(vd, ctx.CancellationToken);
                    var rest = body.Statements.SkipWhile(st => st != decl).Skip(1).ToArray();
                    if (v != null) Loop(rest, v, name);
                    return;
                }
                Report(R2, id, "GameWorld." + name + " used outside a loop that filters it (a loop over it, its variable filtered to own team or Sees)");
            }

            sealed class LoopState
            {
                public HashSet<ISymbol> subjects;   // the loop variable and pure aliases of it (`var t = u;`): what a filter may test
                public HashSet<ISymbol> vars;       // those and every local made from them: what a decision may not read unfiltered
                public bool oreOnly;                // a filter so far kept only ore (then Visible counts as seeing it)
                public bool screened;               // a filter that read the unit has run: a statement past it is reached by some units only
                public List<SyntaxNode> bad;        // shared by copies: every unfiltered decision, not only the first

                public LoopState Copy() => new LoopState
                {
                    subjects = new HashSet<ISymbol>(subjects, SymbolEqualityComparer.Default),
                    vars = new HashSet<ISymbol>(vars, SymbolEqualityComparer.Default), oreOnly = oreOnly, screened = screened, bad = bad,
                };
            }

            /// <summary>Statements of a loop over a unit source. Until a filter to own team or to Sees/Reactable has passed,
            /// only pure `if (...) continue;` filters and pure local declarations may stand: any other statement decides
            /// from the units that reached it (a count, a flag, a pick, a return), named or not.</summary>
            void Loop(IEnumerable<StatementSyntax> stmts, ISymbol v, string name)
            {
                var s = new LoopState
                {
                    subjects = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { v },
                    vars = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { v }, bad = new List<SyntaxNode>(),
                };
                Scan(stmts, s);
                foreach (var b in s.bad)
                    Report(R2, b, "loop over GameWorld." + name + ": decided from '" + v.Name +
                                  "' before an own-team or Sees filter: " + Short(b));
            }

            static string Short(SyntaxNode n)
            {
                var s = string.Join(" ", n.ToString().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
                return s.Length > 90 ? s.Substring(0, 90) + "..." : s;
            }

            /// <summary>True once a filter has passed (the rest of the loop body is free).</summary>
            bool Scan(IEnumerable<StatementSyntax> stmts, LoopState s)
            {
                foreach (var st in stmts)
                {
                    switch (st)
                    {
                        case BlockSyntax b:
                            if (Scan(b.Statements, s)) return true;
                            continue;
                        case EmptyStatementSyntax _:
                            continue;
                        case LocalDeclarationStatementSyntax ld:
                            foreach (var vd in ld.Declaration.Variables)
                            {
                                if (vd.Initializer == null) continue;
                                var init = vd.Initializer.Value;
                                if (HasSideEffect(init)) s.bad.Add(st);
                                var sym = model.GetDeclaredSymbol(vd, ctx.CancellationToken);
                                if (sym == null || !Uses(init, s.vars)) continue;
                                s.vars.Add(sym);
                                if (Strip(init) is IdentifierNameSyntax al && s.subjects.Contains(Sym(al))) s.subjects.Add(sym);
                            }
                            continue;
                        case IfStatementSyntax ifs:
                            // `if (air.Count >= 3) break;` before any filter read a unit: every unit reaches it alike, it decides nothing.
                            if (!s.screened && ifs.Else == null && !Uses(ifs.Condition, s.vars) && !HasSideEffect(ifs.Condition) &&
                                (ifs.Statement is BreakStatementSyntax || ifs.Statement is ContinueStatementSyntax))
                                continue;
                            // A gate: if (own or seen && ...) { ... } -- its body is free; an else is everyone else, judged.
                            // (Asked first: an own-side block ending in `continue` is a gate, not a filter.)
                            var ands = Terms(ifs.Condition, SyntaxKind.LogicalAndExpression);
                            bool oreGate = ands.Any(x => OreTest(x, s, true));
                            int gate = ands.FindIndex(x => OwnTest(x, s, true) || SeenTest(x, s, true, oreGate));
                            // A side effect in the condition counts only before the gate's own test (&& stops short after it).
                            if (ands.Take(gate < 0 ? ands.Count : gate).Any(HasSideEffect)) s.bad.Add(ifs);
                            if (gate >= 0)
                            {
                                if (ifs.Else != null) Scan(new[] { ifs.Else.Statement }, s.Copy());
                                continue;
                            }
                            if (EndsInContinue(ifs.Statement) && ifs.Else == null)
                            {
                                // A filter: its own statements before the continue are judged with what is known so far.
                                if (ifs.Statement is BlockSyntax fb) Scan(fb.Statements.Where(x => !(x is ContinueStatementSyntax)), s.Copy());
                                var ors = Terms(ifs.Condition, SyntaxKind.LogicalOrExpression);
                                if (ors.Any(x => OreTest(x, s, false))) s.oreOnly = true;
                                if (Uses(ifs.Condition, s.vars)) s.screened = true;
                                if (ors.Any(x => OwnTest(x, s, false) || SeenTest(x, s, false, false))) return true;
                                continue;
                            }
                            s.bad.Add(st);
                            continue;
                        default:
                            s.bad.Add(st);
                            continue;
                    }
                }
                return false;
            }

            ISymbol Sym(ExpressionSyntax e) => model.GetSymbolInfo(Strip(e), ctx.CancellationToken).Symbol;

            static bool EndsInContinue(StatementSyntax s)
            {
                if (s is ContinueStatementSyntax) return true;
                return s is BlockSyntax b && b.Statements.Count > 0 && b.Statements.Last() is ContinueStatementSyntax;
            }

            /// <summary>An assignment, ++/--, or a collection-changing call (`seen.Add(u)`): evaluated for every unit, it decides.</summary>
            static bool HasSideEffect(SyntaxNode e) =>
                e.DescendantNodesAndSelf().Any(n => n is AssignmentExpressionSyntax ||
                    n is PostfixUnaryExpressionSyntax || n.IsKind(SyntaxKind.PreIncrementExpression) || n.IsKind(SyntaxKind.PreDecrementExpression) ||
                    (n is InvocationExpressionSyntax inv && inv.Expression is MemberAccessExpressionSyntax ma && Mutators.Contains(ma.Name.Identifier.Text)));

            bool Uses(SyntaxNode n, HashSet<ISymbol> vars) =>
                n.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i =>
                    vars.Contains(model.GetSymbolInfo(i, ctx.CancellationToken).Symbol));

            static List<ExpressionSyntax> Terms(ExpressionSyntax e, SyntaxKind op)
            {
                var r = new List<ExpressionSyntax>();
                void Go(ExpressionSyntax x)
                {
                    x = Strip(x);
                    if (x is BinaryExpressionSyntax be && be.IsKind(op)) { Go(be.Left); Go(be.Right); }
                    else r.Add(x);
                }
                Go(e);
                return r;
            }

            bool IsSubject(ExpressionSyntax e, LoopState s) => s.subjects.Contains(Sym(e));

            /// <summary>`v.team == team` (include) or `v.team != team` (exclude, in a continue filter); v the loop variable itself.</summary>
            bool OwnTest(ExpressionSyntax x, LoopState s, bool include)
            {
                if (!(x is BinaryExpressionSyntax be)) return false;
                if (!be.IsKind(include ? SyntaxKind.EqualsExpression : SyntaxKind.NotEqualsExpression)) return false;
                return (IsVarField(be.Left, s, "team") && IsTeam(be.Right)) || (IsVarField(be.Right, s, "team") && IsTeam(be.Left));
            }

            bool IsVarField(ExpressionSyntax e, LoopState s, string field) =>
                Strip(e) is MemberAccessExpressionSyntax ma && ma.Name.Identifier.Text == field && IsSubject(ma.Expression, s);

            /// <summary>`v.Type == UnitType.Ore` (include) or `!=` (exclude).</summary>
            bool OreTest(ExpressionSyntax x, LoopState s, bool include)
            {
                if (!(x is BinaryExpressionSyntax be)) return false;
                if (!be.IsKind(include ? SyntaxKind.EqualsExpression : SyntaxKind.NotEqualsExpression)) return false;
                bool Ore(ExpressionSyntax e) => Strip(e) is MemberAccessExpressionSyntax m && m.Name.Identifier.Text == "Ore" &&
                                                m.Expression.ToString().EndsWith("UnitType", StringComparison.Ordinal);
                return (IsVarField(be.Left, s, "Type") && Ore(be.Right)) || (IsVarField(be.Right, s, "Type") && Ore(be.Left));
            }

            /// <summary>`Sees(team, v)` / `Reactable(v, ...)` (negated when excluding), v the loop variable itself; `Visible(team, v.pos)`
            /// only for ore (a soldier in a visible cell may be hidden: units need Sees); the table's `sight` calls with v an argument.</summary>
            bool SeenTest(ExpressionSyntax x, LoopState s, bool include, bool oreGate)
            {
                if (!include)
                {
                    if (!(x is PrefixUnaryExpressionSyntax not) || !not.IsKind(SyntaxKind.LogicalNotExpression)) return false;
                    x = Strip(not.Operand);
                }
                if (!(x is InvocationExpressionSyntax inv)) return false;
                string m = inv.Expression is MemberAccessExpressionSyntax ma ? ma.Name.Identifier.Text :
                           inv.Expression is IdentifierNameSyntax i ? i.Identifier.Text : null;
                var args = inv.ArgumentList.Arguments;
                switch (m)
                {
                    case "Sees": return args.Count == 2 && IsTeam(args[0].Expression) && IsSubject(args[1].Expression, s);
                    case "Reactable": return args.Count >= 1 && IsSubject(args[0].Expression, s);
                    case "Visible":
                        return (s.oreOnly || oreGate) && args.Count == 2 && IsTeam(args[0].Expression) && IsVarField(args[1].Expression, s, "pos");
                    default:
                        return m != null && t.sightCalls.Contains(m) && args.Any(a => IsSubject(a.Expression, s));
                }
            }

            /// <summary>A Cmd* call must be paid in its own method: before it in an enclosing block, `if (... !Pay(...) ...) leave;`
            /// (or `!Budget.Spend(...)`, or `!paid` of a local `paid = Pay(...)`), where leave is return, break, continue or throw
            /// (alone or ending a block); or inside the then-branch of `if (Pay(...) && ...)`.</summary>
            void Paid(IdentifierNameSyntax id)
            {
                SyntaxNode n = id;
                while (n != null && !(n is BaseMethodDeclarationSyntax || n is LocalFunctionStatementSyntax ||
                                      n is AnonymousFunctionExpressionSyntax || n is AccessorDeclarationSyntax))
                {
                    SyntaxList<StatementSyntax>? list = n.Parent is BlockSyntax blk ? blk.Statements :
                                                        n.Parent is SwitchSectionSyntax sec ? sec.Statements : (SyntaxList<StatementSyntax>?)null;
                    if (list != null && n is StatementSyntax st)
                    {
                        var before = list.Value.TakeWhile(x => x != st).ToList();
                        var paidLocals = new HashSet<string>(before.OfType<LocalDeclarationStatementSyntax>()
                            .SelectMany(d => d.Declaration.Variables)
                            .Where(v => v.Initializer != null && IsPayCall(v.Initializer.Value))
                            .Select(v => v.Identifier.Text));
                        if (before.Any(b => PayGuard(b, paidLocals))) return;
                    }
                    if (n.Parent is IfStatementSyntax ifs && ifs.Statement == n &&
                        Terms(ifs.Condition, SyntaxKind.LogicalAndExpression).Any(IsPayCall))
                        return;
                    n = n.Parent;
                }
                Report(R3, id, "GameWorld." + id.Identifier.Text + " with no Pay/Budget.Spend guard before it in its method");
            }

            static bool IsPayCall(ExpressionSyntax e)
            {
                if (!(Strip(e) is InvocationExpressionSyntax inv)) return false;
                string m = inv.Expression is MemberAccessExpressionSyntax ma ? ma.Name.Identifier.Text :
                           inv.Expression is IdentifierNameSyntax i ? i.Identifier.Text : null;
                return m == "Pay" || m == "Spend";
            }

            static bool PayGuard(StatementSyntax s, HashSet<string> paidLocals)
            {
                if (!(s is IfStatementSyntax ifs) || !Leaves(ifs.Statement)) return false;
                foreach (var term in Terms(ifs.Condition, SyntaxKind.LogicalOrExpression))
                {
                    if (!(term is PrefixUnaryExpressionSyntax not) || !not.IsKind(SyntaxKind.LogicalNotExpression)) continue;
                    var op = Strip(not.Operand);
                    if (IsPayCall(op)) return true;
                    if (op is IdentifierNameSyntax loc && paidLocals.Contains(loc.Identifier.Text)) return true;
                }
                return false;
            }

            static bool Leaves(StatementSyntax s)
            {
                if (s is ReturnStatementSyntax || s is BreakStatementSyntax || s is ContinueStatementSyntax || s is ThrowStatementSyntax) return true;
                return s is BlockSyntax b && b.Statements.Count > 0 && Leaves(b.Statements.Last());
            }

            // ---- SFAI4: writes into the world ------------------------------------------------------------

            static bool WorldNs(ITypeSymbol type)
            {
                var ns = type?.ContainingNamespace?.ToDisplayString() ?? "";
                return ns == "StarForge.World" || ns.StartsWith("StarForge.World.", StringComparison.Ordinal) ||
                       ns == "StarForge.Sim" || ns.StartsWith("StarForge.Sim.", StringComparison.Ordinal);
            }

            /// <summary>The field or property a target expression writes, through element accesses (`w.factions[t].ore`, `u.queue[0]`).</summary>
            ISymbol Target(ExpressionSyntax e)
            {
                e = Strip(e);
                while (true)
                {
                    var s = model.GetSymbolInfo(e, ctx.CancellationToken).Symbol;
                    if (s is IFieldSymbol || (s is IPropertySymbol p && !p.IsIndexer)) return s;
                    if (e is ElementAccessExpressionSyntax ea) { e = Strip(ea.Expression); continue; }
                    if (s is IPropertySymbol ip && ip.IsIndexer && e is ElementAccessExpressionSyntax ea2) { e = Strip(ea2.Expression); continue; }
                    return null;
                }
            }

            void Written(ExpressionSyntax left, SyntaxNode at)
            {
                if (left is TupleExpressionSyntax tup)
                {
                    foreach (var a in tup.Arguments) Written(a.Expression, at);
                    return;
                }
                if (left is DeclarationExpressionSyntax) return;
                var s = Target(left);
                if (s != null && WorldNs(s.ContainingType))
                    Report(R4, at, s.ContainingType.Name + "." + s.Name + " written: " + Short(at));
            }

            static readonly HashSet<string> Mutators = new HashSet<string>
            {
                "Add", "AddRange", "Remove", "RemoveAt", "RemoveAll", "RemoveRange", "Clear", "Insert", "InsertRange",
                "Sort", "Reverse", "Enqueue", "Dequeue", "Push", "Pop", "TryAdd", "TryRemove", "UnionWith", "ExceptWith",
                "IntersectWith", "SymmetricExceptWith", "CopyTo", "Fill",
            };

            void Called(InvocationExpressionSyntax inv)
            {
                var s = model.GetSymbolInfo(inv, ctx.CancellationToken);
                var m = (s.Symbol ?? s.CandidateSymbols.FirstOrDefault()) as IMethodSymbol;
                if (m == null) return;
                if (m.ReducedFrom != null) m = m.ReducedFrom;
                // A mutating collection call on a world object's field: u.queue.Clear(), w.units.Remove(u).
                if (Mutators.Contains(m.Name) && inv.Expression is MemberAccessExpressionSyntax ma)
                {
                    var owner = Target(ma.Expression);
                    if (owner != null && WorldNs(owner.ContainingType))
                    {
                        Report(R4, inv, owner.ContainingType.Name + "." + owner.Name + "." + m.Name + "() on world state: " + Short(inv));
                        return;
                    }
                }
                // A void method of a world type other than GameWorld (whose members the table classes) changes something.
                var ct = m.ContainingType;
                if (ct == null || !WorldNs(ct) || SymbolEqualityComparer.Default.Equals(ct.OriginalDefinition, gw)) return;
                // A World/Sim helper handed the GameWorld can read anything (MechArmoury.Read scans every enemy): classed or not used.
                if (m.Parameters.Any(pa => SymbolEqualityComparer.Default.Equals(pa.Type.OriginalDefinition, gw)) &&
                    !t.calls.Contains(ct.Name + "." + m.Name))
                {
                    Report(R1, inv, ct.Name + "." + m.Name + "() is handed the GameWorld and is not a table 'call': " + Short(inv));
                    return;
                }
                if (!m.ReturnsVoid || m.MethodKind != MethodKind.Ordinary) return;
                if (t.calls.Contains(ct.Name + "." + m.Name)) return;
                Report(R4, inv, ct.Name + "." + m.Name + "() returns nothing (a change?) and is not a table 'call': " + Short(inv));
            }
        }
    }
}
