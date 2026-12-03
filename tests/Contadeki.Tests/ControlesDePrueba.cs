namespace Contadeki.Tests;

internal static class ControlesDePrueba
{
    internal static IEnumerable<Control> EnumerarDescendientes(this Control padre) =>
        padre.Controls.Cast<Control>().SelectMany(control => control.EnumerarDescendientes().Prepend(control));
}
