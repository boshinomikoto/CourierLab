namespace Participants.Domain.Model.ValueObjects;

// id учасника
public sealed record ParticipantId
{
    public System.Guid Value { get; }

    public ParticipantId(System.Guid value)
    {
        if (value == System.Guid.Empty)
            throw new System.ArgumentException("Ідентифікатор учасника не може бути порожнім.", nameof(value));
        Value = value;
    }

    public static ParticipantId New() => new(System.Guid.NewGuid());
}

// прізвище та ім'я
public sealed record FullName
{
    public string Value { get; }

    public FullName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new System.ArgumentException("Ім'я учасника має бути вказане.", nameof(value));
        Value = value.Trim();
    }
}

// яку роль людина має в доставці
public enum ParticipantRole
{
    // працівник підрозділу, подає заявки на доставку
    Sender,
    // диспетчер: приймає відправлення і планує рейси
    Dispatcher,
    // кур'єр: возить і вручає
    Courier,
    // одержувач: може бути адресатом чи уповноваженим і забирати відправлення
    Recipient,
}

// активний чи деактивований
public enum ParticipantStatus
{
    Active,
    Deactivated,
}
