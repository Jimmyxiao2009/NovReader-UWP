using System;
using System.Collections.Generic;
using NovReader.Models;
using NovReader.Services.Legado;

namespace NovReader.Tests
{
    public static class LegadoEngineTests
    {
        public static IEnumerable<TestCase> Cases()
        {
            yield return new TestCase("Legado 离线 E2E", "HTML 搜索→详情→目录→正文全流程", delegate
            {
                var source = LocalTestSite.SampleSources()[0];
                var engine = new LegadoEngine();
                var books = engine.SearchAsync(source, "测试").GetAwaiter().GetResult();
                TestSuite.EqualInt(2, books.Count, "搜索结果");
                TestSuite.Equal("星辰之主", books[0].Name, "书名");
                TestSuite.Equal("张三", books[0].Author, "作者");

                var book = engine.GetBookInfoAsync(books[0]).GetAwaiter().GetResult();
                TestSuite.Equal("https://local.test/book/1/toc", book.TocUrl, "目录地址");
                var chapters = engine.GetChaptersAsync(book).GetAwaiter().GetResult();
                TestSuite.EqualInt(3, chapters.Count, "章节数量");
                TestSuite.Equal("第一章 启程", chapters[0].Name, "章节名");

                var content = engine.GetContentAsync(book, chapters[0]).GetAwaiter().GetResult();
                TestSuite.Contains(content, "第一段：测试正文。", "正文第一段");
                TestSuite.Contains(content, "CSS 选择器取值成功", "正文第二段");
                TestSuite.NotContains(content, "广告", "正文容器外广告被排除");
                TestSuite.NotContains(content, "script", "脚本被移除");
            });

            yield return new TestCase("Legado 离线 E2E", "JSON 搜索路径返回合成书籍", delegate
            {
                var source = LocalTestSite.SampleSources()[1];
                var engine = new LegadoEngine();
                var books = engine.SearchAsync(source, "测试").GetAwaiter().GetResult();
                TestSuite.EqualInt(2, books.Count, "JSON 搜索数量");
                TestSuite.Equal("JSON 书一", books[0].Name, "JSON 书名");
                TestSuite.Equal("作者甲", books[0].Author, "JSON 作者");
            });

            yield return new TestCase("Legado 离线 E2E", "GBK 章节按 meta  charset 正确解码", delegate
            {
                var source = LocalTestSite.SampleSources()[0];
                var engine = new LegadoEngine();
                var book = engine.SearchAsync(source, "测试").GetAwaiter().GetResult()[0];
                engine.GetBookInfoAsync(book).GetAwaiter().GetResult();
                var chapters = engine.GetChaptersAsync(book).GetAwaiter().GetResult();
                var content = engine.GetContentAsync(book, chapters[1]).GetAwaiter().GetResult();
                TestSuite.Contains(content, "这一章是 GBK 编码", "GBK 中文解码");
                TestSuite.Contains(content, "第二段中文内容", "GBK 第二段");
            });

            yield return new TestCase("Legado 离线 E2E", "正文 nextContentUrl 分页合并且去重", delegate
            {
                var source = LocalTestSite.SampleSources()[0];
                var engine = new LegadoEngine();
                var book = engine.SearchAsync(source, "测试").GetAwaiter().GetResult()[0];
                engine.GetBookInfoAsync(book).GetAwaiter().GetResult();
                var chapters = engine.GetChaptersAsync(book).GetAwaiter().GetResult();
                var content = engine.GetContentAsync(book, chapters[2]).GetAwaiter().GetResult();
                TestSuite.Contains(content, "第一章 第一页内容", "第一页");
                TestSuite.Contains(content, "第一章 第二页内容", "第二页");
            });

            yield return new TestCase("Legado 离线 E2E", "目录 nextTocUrl 顺翻多页并去重", delegate
            {
                var source = new BookSource { Name = "分页目录", Url = "https://local.test/" };
                source.Toc.ChapterList = "@css:#list li";
                source.Toc.ChapterName = "@css:a@text";
                source.Toc.ChapterUrl = "@css:a@href";
                source.Toc.NextTocUrl = "@css:#next@href";
                var book = new Book
                {
                    Name = "分页书",
                    Url = "https://local.test/book/3/toc",
                    TocUrl = "https://local.test/book/3/toc",
                    Source = source
                };
                var engine = new LegadoEngine();
                var chapters = engine.GetChaptersAsync(book).GetAwaiter().GetResult();
                TestSuite.EqualInt(6, chapters.Count, "三页共六章");
                TestSuite.EqualInt(3, engine.LastTocPages, "目录页数");
                TestSuite.Equal("第6章", chapters[5].Name, "最后一章");
            });

            yield return new TestCase("Legado 离线 E2E", "正文翻页遇到下一章地址时停止", delegate
            {
                var source = LocalTestSite.SampleSources()[0];
                var book = new Book { Name = "停止翻页", Url = "https://local.test/book/5/c1.html", Source = source };
                var chapter = new Chapter { Name = "第一章", Url = "https://local.test/book/5/c1.html" };
                var engine = new LegadoEngine();
                var content = engine.GetContentAsync(book, chapter, "https://local.test/book/5/c2.html").GetAwaiter().GetResult();
                TestSuite.Contains(content, "第一章正文", "当前章正文");
                TestSuite.NotContains(content, "第二章正文", "不拼入下一章");
            });

            yield return new TestCase("Legado 离线 E2E", "搜索直接跳转详情页时按详情规则解析", delegate
            {
                var source = LocalTestSite.SampleSources()[0];
                source.SearchUrl = "https://local.test/search-direct";
                var engine = new LegadoEngine();
                var books = engine.SearchAsync(source, "星辰").GetAwaiter().GetResult();
                TestSuite.EqualInt(1, books.Count, "直接详情结果");
                TestSuite.Equal("星辰之主", books[0].Name, "详情书名");
            });
        }
    }
}
