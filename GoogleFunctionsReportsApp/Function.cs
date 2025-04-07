﻿using Google.Cloud.Functions.Framework;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Text.Json;
using GrapeCity.ActiveReports;

namespace GoogleFunctionsReportsApp;

public class Function : IHttpFunction
{
    /// <summary>
    /// JSONを取得し、テンプレートに設定してPDF化。結果のPDFを'report.pdf'として保存しHTTPレスポンスで返却。エラー時は500を返す。
    /// </summary>
    /// <param name="context">リクエストとレスポンスを含むHTTPコンテキスト。</param>
    /// <returns>PDF生成および送信処理の完了を示す非同期タスク。</returns>
    public async Task HandleAsync(HttpContext context)
    {
    // HTTPリクエストオブジェクトを取得
    HttpRequest request = context.Request;

        string Datajson = request.Query["DataJson"].ToString();
        // リクエストボディを取得
        string requestBody = await new StreamReader(request.Body).ReadToEndAsync();

        JsonDocument dataDocument = null;
        if (!string.IsNullOrEmpty(requestBody))
        {
            dataDocument = JsonDocument.Parse(requestBody);
        }
        // クエリパラメータが空の場合、リクエストボディのDataJsonを使用
        if (string.IsNullOrEmpty(Datajson) && dataDocument != null)
        {
            Datajson = JsonSerializer.Serialize(dataDocument.RootElement);
        }

        try
        {
            // アセンブリ取得
            var assembly = Assembly.GetExecutingAssembly();
            var assemblyName = assembly.GetName().Name;

            // レポートファイルのストリームを取得
            var stream = assembly.GetManifestResourceStream(assemblyName + ".Invoice_bluegray.rdlx");
            var streamReader = new StreamReader(stream);

            // レポートファイルを読み込み
            GrapeCity.ActiveReports.PageReport pageReport = new PageReport(streamReader);

            // フォントの設定
            pageReport.FontResolver = new EmbeddedFontResolver();

            // レポートにパラメータを設定
            pageReport.Document.Parameters[0].Values[0].Value = Datajson;

            // PDF出力設定
            GrapeCity.ActiveReports.Export.Pdf.Page.Settings pdfSetting = new GrapeCity.ActiveReports.Export.Pdf.Page.Settings();
            GrapeCity.ActiveReports.Export.Pdf.Page.PdfRenderingExtension pdfRenderingExtension = new GrapeCity.ActiveReports.Export.Pdf.Page.PdfRenderingExtension();
            GrapeCity.ActiveReports.Rendering.IO.MemoryStreamProvider outputProvider = new GrapeCity.ActiveReports.Rendering.IO.MemoryStreamProvider();

            // PDFレンダリング
            pageReport.Document.Render(pdfRenderingExtension, outputProvider, pdfSetting);

            // PDFファイルをMemoryStreamに変換
            System.IO.MemoryStream ms = new System.IO.MemoryStream();
            outputProvider.GetPrimaryStream().OpenStream().CopyTo(ms);

            System.IO.File.WriteAllBytes("report.pdf", ms.ToArray());

            context.Response.ContentType = "application/pdf";
            context.Response.StatusCode = 200;
            context.Response.ContentLength = ms.Length;
            ms.Position = 0;
            await ms.CopyToAsync(context.Response.Body);
            await context.Response.SendFileAsync("report.pdf");
        }
        catch (Exception ex)    // エラー処理
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsync(ex.Message);
        }
    }
}
