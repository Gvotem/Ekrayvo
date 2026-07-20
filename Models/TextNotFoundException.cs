namespace Ekrayvo.Models;

public sealed class TextNotFoundException(string message) : Exception(message);
