using A_Finner.Core.Messaging;
using Android.Database;
using Android.OS;
using Microsoft.Maui.ApplicationModel;
using SmsMessage = A_Finner.Core.Messaging.SmsMessage;

namespace A_Finner.Droid;

/// <summary>Read-only access to the SMS inbox. Only bank senders leave this class.</summary>
public sealed class InboxSmsSource : ISmsInbox
{
    private static Android.Net.Uri Inbox => Android.Net.Uri.Parse("content://sms/inbox")!;
    private static Android.Content.ContentResolver Resolver => Android.App.Application.Context.ContentResolver!;

    public async Task<bool> IsAllowedAsync() =>
        await Permissions.CheckStatusAsync<ReadSms>() == PermissionStatus.Granted;

    public async Task<bool> RequestAccessAsync() =>
        await Permissions.RequestAsync<ReadSms>() == PermissionStatus.Granted;

    public Task<IReadOnlyList<SmsMessage>> ReadSinceAsync(DateTimeOffset since, CancellationToken cancellation = default) =>
        Task.Run<IReadOnlyList<SmsMessage>>(() =>
        {
            var list = new List<SmsMessage>();
            using var cursor = Resolver.Query(Inbox, ["address", "body", "date"], "date >= ?",
                [since.ToUnixTimeMilliseconds().ToString()], "date ASC");
            while (cursor is not null && cursor.MoveToNext())
            {
                cancellation.ThrowIfCancellationRequested();
                var sender = cursor.GetString(0);
                if (sender is null || BankSmsParser.BankOf(sender) is null) continue;
                list.Add(new SmsMessage(sender, cursor.GetString(1) ?? "",
                    DateTimeOffset.FromUnixTimeMilliseconds(cursor.GetLong(2))));
            }
            return list;
        }, cancellation);

    public IDisposable Watch(Action onChanged)
    {
        var observer = new Observer(onChanged);
        Resolver.RegisterContentObserver(Android.Net.Uri.Parse("content://sms")!, true, observer);
        return new Subscription(() => Resolver.UnregisterContentObserver(observer));
    }

    private sealed class Observer(Action onChanged) : ContentObserver(new Handler(Looper.MainLooper!))
    {
        public override void OnChange(bool selfChange) => onChanged();
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        private Action? _dispose = dispose;
        public void Dispose() => Interlocked.Exchange(ref _dispose, null)?.Invoke();
    }

    private sealed class ReadSms : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            [(Android.Manifest.Permission.ReadSms, true)];
    }
}
