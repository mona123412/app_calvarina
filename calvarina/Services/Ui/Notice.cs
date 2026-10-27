using Calvarina.Contracts.Enums;

namespace calvarina.Services.Ui;

public sealed record Notice(Guid Id, NoticeLevel Level, string Text);
