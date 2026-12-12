// =====================================================================
//  GameTypes.cs — Tipos compartidos por TODO el equipo (contrato común)
// ---------------------------------------------------------------------
//  Según "Reglas de Equipo e Integración": este archivo se acuerda entre
//  los 4 programadores. Si alguien necesita añadir un valor, que lo avise
//  en el grupo antes de subirlo para evitar conflictos de merge.
//
//  IMPORTANTE: añadir valores SIEMPRE al final del enum. Unity guarda los
//  enums como números en escenas/prefabs, así que reordenar rompe datos.
// =====================================================================

/// <summary>Recursos que puede guardar el inventario del jugador.</summary>
public enum ResourceType
{
    Olive, // Aceituna (materia prima, la produce el sistema de Nicolás)
    Oil    // Aceite (producto elaborado, lo produce la almazara de Ricardo)
}

/// <summary>Herramienta de recolección equipada por el jugador.</summary>
public enum ToolType
{
    Hands,     // Recolección manual (inicial)
    Stick,     // Vara (primera mejora desbloqueable)
    Mechanical // Opcional: solo si sobra tiempo en la jam
}

/// <summary>Mejoras que se pueden comprar en la tienda (Andrés).</summary>
public enum UpgradeType
{
    StickUnlock,
    BasketCapacity,
    MillSpeed,
    MillCapacity,
    CartSpeed
}
