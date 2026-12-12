using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public int maxCapacity = 10;
    public event Action transportWithHands;
    public ItemData currentTool;
    private int iTool;

    private Dictionary<string, int> objects = new Dictionary<string, int>();
    private List<ItemData> tools = new List<ItemData>();

    public bool pickObject(ItemData item)
    {
        Debug.Log("Inventory recibe: " + item.nameId + " | tipo: " + item.type + " | size: " + item.size); // DEBUG

        if (item.type.Equals(ItemData.ItemType.Object))
        {
            if (objects.ContainsKey(item.nameId))
            {
                if ((objects[item.nameId] + 1) * item.size <= maxCapacity)
                {
                    objects[item.nameId]++; // Si ya existe, sumamos 1 a la cantidad
                    Debug.Log("Guardado " + item.nameId + ", ahora tienes " + objects[item.nameId]); // DEBUG
                    return true;
                }
                else
                {
                    Debug.Log("Espacio lleno");
                    return false;
                }
            }
            else
            {
                if (item.size <= maxCapacity)
                {
                    objects.Add(item.nameId, 1); // Si es nuevo, lo agregamos con cantidad 1
                    Debug.Log("Guardado " + item.nameId + ", ahora tienes 1"); // DEBUG
                    return true;
                }
                else
                {
                    Debug.Log("Objeto demasiado grande, se lanza transportWithHands"); // DEBUG
                    signalTransportWithHands();
                    return false;
                }
            }
        }
        else if (item.type.Equals(ItemData.ItemType.Tool))
        {
            if (tools.Contains(item))
            {
                Debug.Log("Ya lo tienes");
                return false;
            }
            else
            {
                tools.Add(item);
                if (currentTool == null) currentTool = item;
                Debug.Log("Herramienta guardada: " + item.nameId); // DEBUG
                return true;
            }
        }

        Debug.Log("Tipo de item no reconocido: " + item.type); // DEBUG
        return false;
    }

    private void signalTransportWithHands()
    {
        transportWithHands?.Invoke();
    }

    public void OnChangeToolUp()
    {
        if (tools.Count > 0)
        {
            iTool--;
            if (iTool < 0)
            {
                iTool = tools.Count - 1;
            }
            currentTool = tools[iTool];
            Debug.Log("Herramienta Seleccionada " + currentTool); // DEBUG

        }
    }

    public void OnChangeToolDown()
    {
        if (tools.Count > 0)
        {
            iTool++;
            if (iTool > tools.Count - 1)
            {
                iTool = 0;
            }
            currentTool = tools[iTool];
            Debug.Log("Herramienta Seleccionada " + currentTool); // DEBUG
        }
    }
}