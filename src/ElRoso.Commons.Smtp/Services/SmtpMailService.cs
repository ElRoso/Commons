// <copyright file="SmtpMailService.cs" company="El Roso">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ElRoso.Services;

using System.Net;
using System.Net.Mail;
using ElRoso.Domains.Requests;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

internal sealed class SmtpMailService : ISmtpMailService
{
    private readonly IConfiguration configuration;
    private readonly ILogger logger;
    private readonly IHostEnvironment? environment;

    public SmtpMailService(IConfiguration configuration, ILogger<SmtpMailService> logger, IHostEnvironment? environment = null)
        : this(configuration, (ILogger)logger, environment)
    {
    }

    internal SmtpMailService(IConfiguration configuration, ILogger logger, IHostEnvironment? environment = null)
    {
        this.configuration = configuration;
        this.logger = logger;
        this.environment = environment;
    }

    public async Task SendAsync(EmailRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var userName = this.configuration.GetValue<string>("SmtpClient:UserName");
        var password = this.configuration.GetValue<string>("SmtpClient:Password");
        var enableSsl = this.GetEnableSsl();

        using var mailMessage = this.CreateMailMessage(request);
        using var smtpClient = new SmtpClient(
            this.configuration.GetValue<string>("SmtpClient:Host"),
            this.configuration.GetValue<int>("SmtpClient:Port"));
        if (!string.IsNullOrEmpty(userName) || !string.IsNullOrEmpty(password))
        {
            smtpClient.Credentials = new NetworkCredential(userName, password);
        }

        smtpClient.EnableSsl = enableSsl;

        await smtpClient.SendMailAsync(mailMessage, cancellationToken).ConfigureAwait(false);
        this.logger.LogInformation("Email sent successfully.");
    }

    internal bool GetEnableSsl()
    {
        var enableSsl = this.configuration.GetValue("SmtpClient:EnableSsl", true);
        var hasCredentials = !string.IsNullOrEmpty(this.configuration.GetValue<string>("SmtpClient:UserName"))
            || !string.IsNullOrEmpty(this.configuration.GetValue<string>("SmtpClient:Password"));
        var allowInsecure = this.environment?.IsDevelopment() == true
            && this.configuration.GetValue<bool>("SmtpClient:AllowInsecureTransport");

        if (!enableSsl && (hasCredentials || !allowInsecure))
        {
            throw new InvalidOperationException("SMTP requires TLS except for explicitly permitted, unauthenticated development transport.");
        }

        return enableSsl;
    }

    internal MailMessage CreateMailMessage(EmailRequest request)
    {
        var mailMessage = new MailMessage();

        try
        {
            var from = this.configuration.GetValue<string>("SmtpClient:From")
                ?? this.configuration.GetValue<string>("SmtpClient:UserName")
                ?? string.Empty;

            mailMessage.From = new MailAddress(from, this.configuration.GetValue<string>("SmtpClient:DisplayName"));
            mailMessage.Subject = request.Subject;
            mailMessage.Body = request.Body;
            mailMessage.IsBodyHtml = true;

            var replyTo = this.configuration.GetValue<string>("SmtpClient:ReplyTo");
            if (!string.IsNullOrEmpty(replyTo))
            {
                mailMessage.ReplyToList.Add(replyTo);
            }

            request.Recipients.ForEach(x => mailMessage.To.Add(x));
            request.CopyRecipients?.ForEach(x => mailMessage.CC.Add(x));
            request.CarbonCopyRecipients?.ForEach(x => mailMessage.Bcc.Add(x));
            request.AttachFiles?.ForEach(f => mailMessage.Attachments.Add(new Attachment(f.FullName)));

            return mailMessage;
        }
        catch
        {
            mailMessage.Dispose();
            throw;
        }
    }
}
