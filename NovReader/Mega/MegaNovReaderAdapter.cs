using System;

namespace NovReader.Mega
{
    public sealed class MegaNovReaderOptions
    {
        public bool Enabled { get; set; }
        public string ApiBaseUrl { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public string AppId { get; set; } = string.Empty;
    }

    /// <summary>Builds minimal book integration payloads without source credentials or reading progress.</summary>
    public sealed class MegaNovReaderAdapter
    {
        private readonly MegaNovReaderOptions _options;

        public MegaNovReaderAdapter(MegaNovReaderOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public bool CanShare => _options.Enabled &&
            !string.IsNullOrWhiteSpace(_options.AccessToken) &&
            !string.IsNullOrWhiteSpace(_options.AppId);

        public object CreateBookRegistration(string bookId, string title, string author, string coverUrl = null, string userSelectedQuote = null)
        {
            EnsureEnabled();
            if (!string.IsNullOrEmpty(userSelectedQuote))
            {
                throw new ArgumentException("Quotes require an explicit user selection flag in the calling UI.", nameof(userSelectedQuote));
            }

            return new
            {
                content_ref = new { app_id = _options.AppId, content_type_id = "novreader.book", provider_content_id = bookId },
                card_type_id = "novreader.book",
                payload = new { book_id = bookId, title, author, cover_url = coverUrl },
                fallback_title = title,
                fallback_url = (string)null,
                actions = new[] { new { action_id = "open_book", label = "Open in NovReader", uri = "novreader://book/" + Uri.EscapeDataString(bookId), requires_installed_app = true } },
                audience = "self"
            };
        }

        public object CreateReadingActivity(string bookId, string title)
        {
            EnsureEnabled();
            return new
            {
                activity_type_id = "novreader.reading.started",
                client_activity_id = Guid.NewGuid().ToString("N"),
                content_ref = new { app_id = _options.AppId, content_type_id = "novreader.book", provider_content_id = bookId },
                started_at = DateTimeOffset.UtcNow,
                payload = new { title },
                device_id = (string)null
            };
        }

        public string CreateBookDeepLink(string bookId)
        {
            return "novreader://book/" + Uri.EscapeDataString(bookId);
        }

        private void EnsureEnabled()
        {
            if (!CanShare)
            {
                throw new InvalidOperationException("Mega integration is disabled or not authenticated.");
            }
        }
    }
}
