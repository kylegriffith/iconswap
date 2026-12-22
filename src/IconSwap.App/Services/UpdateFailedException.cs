namespace IconSwap.App.Services;

/// <summary>Checking for or installing an update failed, for example because there is no internet.</summary>
public sealed class UpdateFailedException(Exception inner) : Exception(inner.Message, inner);
