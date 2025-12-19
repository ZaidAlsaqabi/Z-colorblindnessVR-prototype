using UnityEngine;

public enum FruitType
{
    Apple,
    Pear,
    Orange,
    Banana,
}

public class FruitTypeIdentifier : MonoBehaviour
{
    [Header("Fruit Type")]
    [Tooltip("The type of this fruit")]
    public FruitType fruitType = FruitType.Apple;

    void Start()
    {
        if (GetComponent<FruitCollectable>() == null)
        {

        }
    }
}

