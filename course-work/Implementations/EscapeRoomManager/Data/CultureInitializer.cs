using System.Globalization;
using System.Runtime.CompilerServices;

namespace EscapeRoomManager.Data;

/// <summary>
/// Принуждава инвариантна култура (десетичен разделител ".") за цялото приложение.
/// Без това на Windows с български регионални настройки "7.5" (Rating, цена) не се приема от сървъра.
/// Изпълнява се автоматично при зареждане на асемблито – не е нужна промяна в Program.cs.
/// </summary>
internal static class CultureInitializer
{
    [ModuleInitializer]
    internal static void Init()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }
}
