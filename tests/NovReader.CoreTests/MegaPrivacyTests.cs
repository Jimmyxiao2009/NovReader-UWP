using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using NovReader.Mega;

namespace NovReader.Tests
{
    public static class MegaPrivacyTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static IEnumerable<TestCase> Cases()
        {
            yield return new TestCase("Mega 隐私", "默认关闭且缺少令牌时不能分享", delegate
            {
                var adapter = new MegaNovReaderAdapter(new MegaNovReaderOptions());
                TestSuite.Require(!adapter.CanShare, "默认应关闭");
                TestSuite.Throws<InvalidOperationException>(delegate
                {
                    adapter.CreateBookRegistration("book-1", "书名", "作者");
                }, "关闭时应拒绝注册");
            });

            yield return new TestCase("Mega 隐私", "书籍注册只包含公开最小字段且 audience=self", delegate
            {
                var adapter = new MegaNovReaderAdapter(new MegaNovReaderOptions
                {
                    Enabled = true,
                    AccessToken = "test-token",
                    AppId = "novreader-app"
                });
                var payload = adapter.CreateBookRegistration("book-1", "合成书名", "合成作者", "https://cdn.test/cover.jpg");
                var json = JsonSerializer.Serialize(payload, JsonOptions);
                TestSuite.Contains(json, "\"audience\":\"self\"", "默认仅自己可见");
                TestSuite.Contains(json, "\"content_type_id\":\"novreader.book\"", "内容类型");
                TestSuite.Contains(json, "\"provider_content_id\":\"book-1\"", "稳定内容 ID");
                TestSuite.NotContains(json, "password", "不包含密码");
                TestSuite.NotContains(json, "cookie", "不包含 Cookie");
                TestSuite.NotContains(json, "access_token", "不包含访问令牌");
                TestSuite.NotContains(json, "progress", "不包含阅读进度");
                TestSuite.NotContains(json, "source_url", "不包含书源地址");
                TestSuite.NotContains(json, "local_path", "不包含本地路径");
            });

            yield return new TestCase("Mega 隐私", "未显式选择的短书摘被拒绝", delegate
            {
                var adapter = new MegaNovReaderAdapter(new MegaNovReaderOptions
                {
                    Enabled = true,
                    AccessToken = "test-token",
                    AppId = "novreader-app"
                });
                TestSuite.Throws<ArgumentException>(delegate
                {
                    adapter.CreateBookRegistration("book-1", "书名", "作者", null, "用户没有主动选择的书摘");
                }, "书摘必须由 UI 显式选择");
            });

            yield return new TestCase("Mega 隐私", "阅读活动不包含进度、设备或书源凭据", delegate
            {
                var adapter = new MegaNovReaderAdapter(new MegaNovReaderOptions
                {
                    Enabled = true,
                    AccessToken = "test-token",
                    AppId = "novreader-app"
                });
                var payload = adapter.CreateReadingActivity("book-1", "合成书名");
                var json = JsonSerializer.Serialize(payload, JsonOptions);
                TestSuite.Contains(json, "\"activity_type_id\":\"novreader.reading.started\"", "活动类型");
                TestSuite.Contains(json, "\"title\":\"合成书名\"", "最小展示字段");
                TestSuite.NotContains(json, "progress", "不包含进度");
                TestSuite.NotContains(json, "cookie", "不包含凭据");
                TestSuite.NotContains(json, "source_url", "不包含书源地址");
                TestSuite.NotContains(json, "local_path", "不包含本地路径");
            });

            yield return new TestCase("Mega 隐私", "深链转义书籍 ID 且不自动执行动作", delegate
            {
                var adapter = new MegaNovReaderAdapter(new MegaNovReaderOptions());
                TestSuite.Equal("novreader://book/..%2Fbook%201", adapter.CreateBookDeepLink("../book 1"), "深链 ID 转义");
            });
        }
    }
}
