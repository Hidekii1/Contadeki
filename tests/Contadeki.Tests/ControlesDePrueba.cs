namespace Contadeki.Tests;

internal static class ControlesDePrueba
{
    internal static IEnumerable<Control> Descendientes(this Control padre) =>
        padre.Controls.Cast<Control>().SelectMany(control => control.Descendientes().Prepend(control));
}
