using System;
using System.Collections.Generic;
using NovReader.Models;
using NovReader.Services.Legado;

namespace NovReader.Tests
{
    public static class LegadoRuleTests
    {
        public static IEnumerable<TestCase> Cases()
        {
            yield return new TestCase("Legado 规则", "JSON 解析与序列化往返保留中文和转义", delegate
            {
                var json = LegadoJson.Parse("{\"name\":\"测试\",\"quote\":\"a\\\"b\",\"items\":[1,true,null]}");
                TestSuite.Require(json != null, "JSON 应解析");
                TestSuite.Equal("测试", json.Get("name").AsString(), "中文字段");
                TestSuite.Equal(3, json.Get("items").Count, "数组长度");
                var roundTrip = LegadoJson.Parse(json.ToJson());
                TestSuite.Equal("a\"b", roundTrip.Get("quote").AsString(), "转义往返");
            });

            yield return new TestCase("Legado 规则", "JSONPath 支持属性、通配、递归与负索引", delegate
            {
                var root = LegadoJson.Parse("{\"data\":{\"list\":[{\"name\":\"甲\"},{\"name\":\"乙\"}]},\"nested\":{\"name\":\"丙\"}}");
                TestSuite.Equal("乙", JsonPath.SelectFirst(root, "$.data.list[-1].name").AsString(), "负索引");
                TestSuite.Equal(2, JsonPath.Select(root, "$.data.list[*].name").Count, "通配");
                TestSuite.Equal(3, JsonPath.Select(root, "$..name").Count, "递归数量");
                TestSuite.Require(JsonPath.Select(root, "$..name").Exists(value => value.AsString() == "丙"), "递归应包含嵌套节点");
            });

            yield return new TestCase("Legado 规则", "Legado 书源 JSON 导入导出保持规则字段", delegate
            {
                const string sourceJson = "[{\"bookSourceName\":\"合成书源\",\"bookSourceUrl\":\"https://local.test/\",\"enabled\":true,\"searchUrl\":\"https://local.test/search?q={{key}}\",\"ruleSearch\":{\"bookList\":\"@css:.book\",\"name\":\"@css:h3@text\"},\"ruleToc\":{\"chapterList\":\"@css:#list dd\",\"chapterName\":\"a@text\",\"chapterUrl\":\"a@href\",\"nextTocUrl\":\"@css:#next@href\"}}]";
                var sources = LegadoSourceJson.Parse(sourceJson);
                TestSuite.EqualInt(1, sources.Count, "导入数量");
                TestSuite.Equal("合成书源", sources[0].Name, "书源名称");
                TestSuite.Equal("@css:.book", sources[0].Search.BookList, "搜索规则");
                TestSuite.Equal("@css:#next@href", sources[0].Toc.NextTocUrl, "目录分页规则");
                var roundTrip = LegadoSourceJson.Parse(LegadoSourceJson.Serialize(sources));
                TestSuite.EqualInt(1, roundTrip.Count, "导出后数量");
                TestSuite.Equal(sources[0].Toc.NextTocUrl, roundTrip[0].Toc.NextTocUrl, "规则往返");
            });

            yield return new TestCase("Legado 规则", "CSS 选择器支持子代、属性与列表伪类", delegate
            {
                var doc = RuleEngine.ParseHtml("<ul id='list'><li class='book'><a href='/1'>One</a></li><li class='book'><a href='/2'>Two</a></li></ul>");
                TestSuite.EqualInt(2, CssSelector.Select(doc, "#list > li.book a[href^='/']").Count, "子代与属性选择器");
                TestSuite.Equal("Two", Html.InnerText(CssSelector.SelectFirst(doc, "li.book:last-child a")), "last-child");
                TestSuite.Equal("One", Html.InnerText(CssSelector.SelectFirst(doc, "li.book:eq(0) a")), "eq");
            });

            yield return new TestCase("Legado 规则", "Jsoup 默认规则支持 class/tag/id 与索引", delegate
            {
                var doc = RuleEngine.ParseHtml("<div id='root'><span class='book'>A</span><span class='book'>B</span><a href='/x'>X</a></div>");
                TestSuite.EqualInt(2, JsoupRule.SelectSingle(doc, "class.book").Count, "class");
                TestSuite.Equal("B", Html.InnerText(JsoupRule.SelectSingle(doc, "class.book.-1")[0]), "负索引");
                TestSuite.Equal("X", Html.InnerText(JsoupRule.SelectSingle(doc, "tag.a")[0]), "tag");
                TestSuite.EqualInt(1, JsoupRule.SelectSingle(doc, "id.root").Count, "id");
            });

            yield return new TestCase("Legado 规则", "XPath 子集支持属性、文本与 contains", delegate
            {
                var doc = RuleEngine.ParseHtml("<ul><li class='book'><a href='/1'>One</a></li><li class='book'><a href='/2'>Two</a></li></ul>");
                TestSuite.Equal("/2", XPathQuery.SelectFirstString(doc, "//li[@class='book'][2]/a/@href"), "属性与位置");
                TestSuite.Equal("One", XPathQuery.SelectFirstString(doc, "//li[contains(@class,'book')][1]/a/text()"), "contains 与文本");
            });

            yield return new TestCase("Legado 规则", "RuleEngine 处理 CSS、JSONPath、模板与空规则", delegate
            {
                var html = RuleEngine.ParseHtml("<h1 class='title'>星辰</h1>");
                TestSuite.Equal("星辰", RuleEngine.SelectString("@css:.title@text", html), "CSS 规则");
                TestSuite.Equal("", RuleEngine.SelectString("", html), "空规则返回空");
                var json = LegadoJson.Parse("{\"id\":42,\"name\":\"甲\"}");
                TestSuite.Equal("/book/42", RuleEngine.SelectString("/book/{{$.id}}", json), "模板规则");
                TestSuite.Equal("甲", RuleEngine.SelectString("$.name", json), "JSONPath 规则");
            });

            yield return new TestCase("Legado 规则", "URL 规则替换变量并解析请求选项", delegate
            {
                var parameters = new Dictionary<string, string> { { "key", "A B" }, { "page", "2" } };
                var built = LegadoUrl.Build("https://local.test/", "/search?q={{key}}&p={{page}}", parameters);
                TestSuite.Equal("https://local.test/search?q=A%20B&p=2", built, "URL 变量替换");
                var rule = UrlRule.Parse("https://local.test/", "/search?q={{key}},{\"method\":\"POST\",\"body\":\"q={{key}}\",\"headers\":{\"X-Test\":\"yes\"}}", parameters);
                TestSuite.Equal("POST", rule.Method, "POST 选项");
                TestSuite.Equal("q=A%20B", rule.Body, "body 变量替换");
                TestSuite.Contains(rule.HeaderLines, "X-Test: yes", "请求头");
            });

            yield return new TestCase("Legado 规则", "HTML 清理移除脚本并解码实体", delegate
            {
                string plain = Html.ToPlainText("<p>A &amp; B</p><script>bad()</script><style>bad</style>");
                TestSuite.Contains(plain, "A & B", "实体解码");
                TestSuite.NotContains(plain, "bad", "脚本与样式移除");
                TestSuite.Equal("正文", LegadoEngine.SanitizeContent("<p>正文</p>"), "正文清理");
            });
        }
    }
}
