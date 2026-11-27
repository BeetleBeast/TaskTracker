using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>A link as the API sends and receives it (the same shape in both directions).</summary>
    public class LinkDto
    {
        [Description("Absolute http or https URL, up to 2000 characters. Required.")]
        public string? Url { get; set; }

        [Description("A short text to show instead of the URL, up to 200 characters. Optional.")]
        public string? Label { get; set; }

        [Description("Absolute http or https URL of a preview image, up to 2000 characters. Optional.")]
        public string? ThumbnailUrl { get; set; }
    }

    /// <summary>The rules for a list of links (shared by tasks and groups), and its conversions.</summary>
    public static class LinkMappings
    {
        public const int MaxLinks = 20;
        public const int MaxUrlLength = 2000;
        public const int MaxLabelLength = 200;

        public static IEnumerable<ValidationResult> Validate(IReadOnlyList<LinkDto?>? links, string field)
        {
            if (links is null) yield break;

            if (links.Count > MaxLinks)
                yield return new ValidationResult($"At most {MaxLinks} links are allowed.", [field]);

            for (var i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (link is null)
                {
                    yield return new ValidationResult($"Link {i} is null.", [field]);
                    continue;
                }

                if (UrlProblem(link.Url, required: true) is { } urlProblem)
                    yield return new ValidationResult($"Link {i}: url {urlProblem}", [field]);

                if (UrlProblem(link.ThumbnailUrl, required: false) is { } thumbProblem)
                    yield return new ValidationResult($"Link {i}: thumbnailUrl {thumbProblem}", [field]);

                if (link.Label is { } label && label.Trim().Length > MaxLabelLength)
                    yield return new ValidationResult($"Link {i}: label must be at most {MaxLabelLength} characters.", [field]);
            }
        }

        private static string? UrlProblem(string? value, bool required)
        {
            if (string.IsNullOrWhiteSpace(value))
                return required ? "is required." : null;

            var url = value.Trim();
            if (url.Length > MaxUrlLength)
                return $"must be at most {MaxUrlLength} characters.";

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
                return "must be an absolute http or https URL.";

            return null;
        }

        // Trims; a blank label or thumbnail becomes null. Keeps order and duplicates.
        public static List<Link> ToLinks(this IEnumerable<LinkDto?>? dtos) =>
            dtos is null
                ? []
                : dtos.Where(d => d is not null)
                      .Select(d => new Link(
                          d!.Url!.Trim(),
                          string.IsNullOrWhiteSpace(d.Label) ? null : d.Label.Trim(),
                          string.IsNullOrWhiteSpace(d.ThumbnailUrl) ? null : d.ThumbnailUrl.Trim()))
                      .ToList();

        public static List<LinkDto> ToDtos(this IEnumerable<Link> links) =>
            links.Select(l => new LinkDto { Url = l.Url, Label = l.Label, ThumbnailUrl = l.ThumbnailUrl }).ToList();
    }
}
