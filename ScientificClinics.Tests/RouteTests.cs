using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>
/// Scans every .cshtml under ScientificClinics.Web/Views and checks it against the real controllers (reflection).
/// No database needed. Rules:
///  1. every asp-controller/asp-action and Url.Action("A"[,"C"]) must resolve to a public action;
///  2. an &lt;a&gt; / Url.Action link must reach an action that accepts GET (state changes are POST-only);
///  3. a &lt;form asp-action&gt; must reach an action that accepts POST and say method="post" or method="get";
///  4. a plain &lt;form action="..."&gt; is forbidden (it gets no antiforgery token) unless the file renders one itself;
///  5. no href="#" placeholders;
///  6. every view (except partials) has an action of the same name, or is named in a View("...") call;
///  7. the global AutoValidateAntiforgeryToken filter is registered.
/// Razor comments (@* ... *@) are ignored.
/// </summary>
public class RouteTests
{
    private record ActionInfo(bool AcceptsGet, bool AcceptsPost);

    private static readonly Dictionary<string, Dictionary<string, ActionInfo>> Controllers = LoadControllers();

    private static Dictionary<string, Dictionary<string, ActionInfo>> LoadControllers()
    {
        var result = new Dictionary<string, Dictionary<string, ActionInfo>>(StringComparer.OrdinalIgnoreCase);
        foreach (var type in typeof(Program).Assembly.GetTypes()
                     .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t.IsPublic))
        {
            var name = type.Name.EndsWith("Controller") ? type.Name[..^"Controller".Length] : type.Name;
            var actions = new Dictionary<string, ActionInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (m.IsSpecialName || m.GetCustomAttribute<NonActionAttribute>() != null) continue;
                var verbs = m.GetCustomAttributes().OfType<IActionHttpMethodProvider>()
                             .SelectMany(a => a.HttpMethods).Select(v => v.ToUpperInvariant()).ToList();
                bool get = verbs.Count == 0 || verbs.Contains("GET");
                bool post = verbs.Count == 0 || verbs.Contains("POST");
                actions[m.Name] = actions.TryGetValue(m.Name, out var prev)
                    ? new ActionInfo(prev.AcceptsGet || get, prev.AcceptsPost || post)   // GET + POST overloads
                    : new ActionInfo(get, post);
            }
            result[name] = actions;
        }
        return result;
    }

    private static string ViewsDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "ScientificClinics.Web", "Views");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("ScientificClinics.Web/Views not found above " + AppContext.BaseDirectory);
    }

    private static string ReadView(string path) =>
        Regex.Replace(File.ReadAllText(path), @"@\*.*?\*@", "", RegexOptions.Singleline);

    private static string Line(string text, int index) => (text.Take(index).Count(c => c == '\n') + 1).ToString();

    [Fact]
    public void Every_link_and_form_in_the_views_resolves_to_a_real_action()
    {
        var problems = new List<string>();
        var views = ViewsDir();

        foreach (var file in Directory.EnumerateFiles(views, "*.cshtml", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(views, file).Replace('\\', '/');
            var folder = new DirectoryInfo(Path.GetDirectoryName(file)!).Name;
            var text = ReadView(file);

            foreach (Match m in Regex.Matches(text, @"<(a|form)\b[^>]*>", RegexOptions.Singleline))
            {
                var tag = m.Value; var kind = m.Groups[1].Value; var where = $"{rel}:{Line(text, m.Index)}";

                if (kind == "a" && tag.Contains("href=\"#\"")) problems.Add($"{where} dead href=\"#\"");

                var action = Regex.Match(tag, "asp-action=\"([^\"]+)\"");
                if (!action.Success)
                {
                    if (kind == "form" && Regex.IsMatch(tag, @"\saction=""") && !tag.Contains("method=\"get\"", StringComparison.OrdinalIgnoreCase)
                        && !text.Contains("AntiForgeryToken()"))
                        problems.Add($"{where} plain <form action> (no antiforgery token)");
                    continue;
                }

                var ctl = Regex.Match(tag, "asp-controller=\"([^\"]+)\"");
                if (!ctl.Success && folder == "Shared") continue;       // shared views: current controller unknown
                var c = ctl.Success ? ctl.Groups[1].Value : folder;
                var a = action.Groups[1].Value;

                if (!Controllers.TryGetValue(c, out var acts) || !acts.TryGetValue(a, out var info))
                { problems.Add($"{where} unresolved {c}/{a}"); continue; }

                if (kind == "a" && !info.AcceptsGet) problems.Add($"{where} <a> to POST-only {c}/{a}");
                if (kind == "form")
                {
                    if (!info.AcceptsPost) problems.Add($"{where} <form> to GET-only {c}/{a}");
                    if (!Regex.IsMatch(tag, "method=\"(post|get)\"", RegexOptions.IgnoreCase))
                        problems.Add($"{where} form {c}/{a} without explicit method");
                }
            }

            // Url.Action(...) in links. The ones inside data-confirm-post="..." are POST targets by design.
            foreach (Match m in Regex.Matches(text, @"(?<!data-confirm-post=""@)Url\.Action\(\s*""(\w+)""(?:\s*,\s*""(\w+)"")?"))
            {
                var c = m.Groups[2].Success ? m.Groups[2].Value : folder;
                var a = m.Groups[1].Value;
                if (folder == "Shared" && !m.Groups[2].Success) continue;
                var where = $"{rel}:{Line(text, m.Index)}";
                if (!Controllers.TryGetValue(c, out var acts) || !acts.TryGetValue(a, out var info))
                    problems.Add($"{where} Url.Action unresolved {c}/{a}");
                else if (!info.AcceptsGet)
                    problems.Add($"{where} Url.Action to POST-only {c}/{a}");
            }

            // data-confirm-post targets must be POST-capable
            foreach (Match m in Regex.Matches(text, @"data-confirm-post=""@Url\.Action\(""(\w+)"",\s*""(\w+)""\)"""))
            {
                var where = $"{rel}:{Line(text, m.Index)}";
                if (!Controllers.TryGetValue(m.Groups[2].Value, out var acts) || !acts.TryGetValue(m.Groups[1].Value, out var info) || !info.AcceptsPost)
                    problems.Add($"{where} data-confirm-post target {m.Groups[2].Value}/{m.Groups[1].Value} is not a POST action");
            }
        }

        Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems.OrderBy(p => p)));
    }

    [Fact]
    public void Every_view_has_an_action_or_is_returned_by_name()
    {
        var views = ViewsDir();
        var controllersSrc = Path.Combine(Path.GetDirectoryName(views)!, "Controllers");
        var problems = new List<string>();

        foreach (var dir in Directory.GetDirectories(views).Where(d => Path.GetFileName(d) != "Shared"))
        {
            var folder = Path.GetFileName(dir);
            var src = Path.Combine(controllersSrc, folder + "Controller.cs");
            var code = File.Exists(src) ? File.ReadAllText(src) : "";
            Controllers.TryGetValue(folder, out var acts);
            foreach (var file in Directory.GetFiles(dir, "*.cshtml").Where(f => !Path.GetFileName(f).StartsWith('_')))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                bool hasAction = acts != null && acts.ContainsKey(name);
                if (!hasAction && !code.Contains($"\"{name}\"")) problems.Add($"Views/{folder}/{name}.cshtml has no action");
            }
        }
        Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Global_antiforgery_filter_is_registered()
    {
        using var factory = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>();
        var options = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value;
        Assert.Contains(options.Filters, f =>
            f is AutoValidateAntiforgeryTokenAttribute ||
            (f is TypeFilterAttribute tf && tf.ImplementationType == typeof(AutoValidateAntiforgeryTokenAttribute)));
    }
}
