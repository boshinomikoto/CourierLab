namespace Handover.Domain.Model.ValueObjects;

// id вручення, тобто кореня ShipmentHandover
public sealed record HandoverId
{
    public System.Guid Value { get; }

    public HandoverId(System.Guid value)
    {
        if (value == System.Guid.Empty)
            throw new System.ArgumentException("Ідентифікатор вручення не може бути порожнім.", nameof(value));
        Value = value;
    }

    public static HandoverId New() => new(System.Guid.NewGuid());
}

// id відправлення, саме відправлення живе в прийманні
public sealed record ShipmentId
{
    public System.Guid Value { get; }

    public ShipmentId(System.Guid value)
    {
        if (value == System.Guid.Empty)
            throw new System.ArgumentException("Ідентифікатор відправлення не може бути порожнім.", nameof(value));
        Value = value;
    }

    public static ShipmentId New() => new(System.Guid.NewGuid());
}

// id людини: адресата, уповноваженого чи того, хто отримав
public sealed record PersonId
{
    public System.Guid Value { get; }

    public PersonId(System.Guid value)
    {
        if (value == System.Guid.Empty)
            throw new System.ArgumentException("Ідентифікатор особи не може бути порожнім.", nameof(value));
        Value = value;
    }

    public static PersonId New() => new(System.Guid.NewGuid());
}

// id рейсу, сам рейс живе в «Рейсах»
public sealed record TripId
{
    public System.Guid Value { get; }

    public TripId(System.Guid value)
    {
        if (value == System.Guid.Empty)
            throw new System.ArgumentException("Ідентифікатор рейсу не може бути порожнім.", nameof(value));
        Value = value;
    }

    public static TripId New() => new(System.Guid.NewGuid());
}

// прибуття на об'єкт копія факту доставлено від рейсів
public sealed record Arrival
{
    public TripId Trip { get; }
    public System.DateTimeOffset At { get; }

    public Arrival(TripId trip, System.DateTimeOffset at)
    {
        System.ArgumentNullException.ThrowIfNull(trip);
        if (at == default)
            throw new System.ArgumentException("Час прибуття має бути вказаний.", nameof(at));
        Trip = trip;
        At = at;
    }
}

// уповноваження: адресат дозволяє комусь іншому забрати відправлення.
// як його оформлюють, досі не з'ясували,
// тому тут тільки факт хто кого уповноважив
public sealed record Authorization
{
    public PersonId GrantedBy { get; }
    public PersonId GrantedTo { get; }

    public Authorization(PersonId grantedBy, PersonId grantedTo)
    {
        System.ArgumentNullException.ThrowIfNull(grantedBy);
        System.ArgumentNullException.ThrowIfNull(grantedTo);
        if (grantedBy == grantedTo)
            throw new System.ArgumentException("Особа не може уповноважити сама себе.", nameof(grantedTo));
        GrantedBy = grantedBy;
        GrantedTo = grantedTo;
    }

    public bool Allows(PersonId addressee, PersonId receiver) =>
        GrantedBy == addressee && GrantedTo == receiver;
}

// розписка про отримання
public sealed record Receipt
{
    public PersonId SignedBy { get; }
    public System.DateTimeOffset SignedAt { get; }

    public Receipt(PersonId signedBy, System.DateTimeOffset signedAt)
    {
        System.ArgumentNullException.ThrowIfNull(signedBy);
        if (signedAt == default)
            throw new System.ArgumentException("Час підписання розписки має бути вказаний.", nameof(signedAt));
        SignedBy = signedBy;
        SignedAt = signedAt;
    }
}

// хто ця людина у врученні
public enum HandoverRole
{
    // кур'єр: вручає і записує невдалі спроби
    Courier,
    // одержувач: може забрати відправлення
    Recipient,
}

// хто діє у врученні. «Учасники» вже перевірили, що людина зареєстрована,
// активна і має цю роль, а ми лише дивимось на роль
public sealed record Actor
{
    public PersonId Person { get; }
    public HandoverRole Role { get; }

    public Actor(PersonId person, HandoverRole role)
    {
        System.ArgumentNullException.ThrowIfNull(person);
        if (!System.Enum.IsDefined(role))
            throw new System.ArgumentException("Невідома роль у врученні.", nameof(role));
        Person = person;
        Role = role;
    }
}

// чому не вийшло вручити (ЛР 1, подія 7б)
public enum FailureReason
{
    // одержувача немає на місці
    RecipientAbsent,
    // людина є, але адресат її не уповноважував
    NotAuthorized,
    // одержувач відмовився брати
    Refused,
}

// записана невдала спроба вручення
public sealed record FailedAttempt
{
    public TripId Trip { get; }
    public System.DateTimeOffset ArrivedAt { get; }
    public FailureReason Reason { get; }
    public System.DateTimeOffset RecordedAt { get; }
    public PersonId RecordedBy { get; }

    public FailedAttempt(
        TripId trip,
        System.DateTimeOffset arrivedAt,
        FailureReason reason,
        System.DateTimeOffset recordedAt,
        PersonId recordedBy)
    {
        System.ArgumentNullException.ThrowIfNull(trip);
        System.ArgumentNullException.ThrowIfNull(recordedBy);
        if (!System.Enum.IsDefined(reason))
            throw new System.ArgumentException("Причину невдалого вручення має бути вказано.", nameof(reason));
        if (recordedAt < arrivedAt)
            throw new System.ArgumentException("Невдалу спробу не можна зафіксувати раніше прибуття.", nameof(recordedAt));
        Trip = trip;
        ArrivedAt = arrivedAt;
        Reason = reason;
        RecordedAt = recordedAt;
        RecordedBy = recordedBy;
    }
}
