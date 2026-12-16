using System;
using System.Collections.Generic;
using NovReader.Models;
using NovReader.Services;
using NovReader.Services.Legado;

namespace NovReader.Tests
{
    public static class LegadoEngineTests
    {
        public static IEnumerable<TestCase> Cases()
        {
            yield return new TestCase("搜索", "书名作者组合、精准过滤与归并", delegate
            {
                TestSuite.Require(SearchRanking.IsRelevant("三体", "作者：刘慈欣 著", "《三体》 刘慈欣"), "书名与作者分别匹配");
                TestSuite.Require(SearchRanking.IsRelevant("三体", "刘慈欣", "刘慈欣 三体"), "作者可以在前");
                TestSuite.Require(!SearchRanking.IsRelevant("三体", "佚名", "三体 刘慈欣"), "缺少作者不应通过精准过滤");
                TestSuite.Equal(SearchRanking.BookKey("ＡＢＣ", "作者：张三"), SearchRanking.BookKey("［abc］", "张三著"), "全角括号与作者前缀");
                TestSuite.Require(SearchRanking.Score("三体", "刘慈欣", "三体 刘慈欣") >
                    SearchRanking.Score("三体", "佚名", "三体 刘慈欣"), "组合完全匹配优先");
                TestSuite.Require(SearchRanking.Score("长篇", "张三", "张三") >
                    SearchRanking.Score("寻找张三", "李四", "张三"), "完整作者优先于书名部分匹配");
            });

            yield return new TestCase("搜索", "组合查询补搜、分页与去重", delegate
            {
                var engine = new LegadoEngine();
                var source = LocalTestSite.SampleSources()[0];
                source.SearchUrl = "https://local.test/search?key={{key}}&page={{page}}";
                TestSuite.Require(SearchRanking.SupportsPaging(source.SearchUrl), "分页占位符");
                TestSuite.Require(!SearchRanking.SupportsPaging("/search?page=1&key={{key}}"), "固定页码");
                TestSuite.Equal("My Book", SearchRanking.SourceKeyword("《My Book》 张三"), "保留书名中的空格");
                var books = MultiSearch.SearchBooksAsync(engine, source, "test author", 2,
                    System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                TestSuite.Contains(engine.LastUrl, "key=test&page=2", "补搜使用首词和原页码");
                TestSuite.EqualInt(2, books.Count, "补搜不重复添加相同地址");
            });

            yield return new TestCase("搜索", "取消时立即返回且保留已完成的结果", delegate
            {
                var pending = new System.Threading.Tasks.TaskCompletionSource<int>();
                using (var cancel = new System.Threading.CancellationTokenSource())
                {
                    var search = MultiSearch.WhenDoneOrCancelled(pending.Task, cancel.Token);
                    cancel.Cancel();
                    TestSuite.Require(search.Wait(1000), "取消后不等待在途请求");
                    TestSuite.EqualInt(-1, search.Result, "已停止");
                    pending.SetResult(5);
                    TestSuite.EqualInt(-1, search.Result, "迟到结果不覆盖已停止状态");
                }
            });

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
