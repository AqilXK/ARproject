// 1/5/2026 AI-Tag
// This was created with the help of Assistant, a Unity Artificial Intelligence product.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MeasureManager : MonoBehaviour
{
    [Header("Prefabs & References")]
    [SerializeField] private LineManager lineManagerPrefab;
    [SerializeField] private Transform pointTransform; // Visual cursor point
    [SerializeField] private GameObject snapPoint; // External snap system
    
    [Header("UI & Settings")]
    [SerializeField] private TMP_Text surfaceAreaText;
    [SerializeField] private Image selectedColorImage;
    [SerializeField] private Color selectedColor = Color.green;

    // Internal State
    private List<LineManager> spawnedLines = new List<LineManager>();
    private LineManager lineManagerSpawnObject;

    public Color SelectedColor
    {
        get => selectedColor;
        set
        {
            selectedColor = value;
            if (selectedColorImage != null)
                selectedColorImage.color = selectedColor;
        }
    }

    public GameObject SnapPoint
    {
        get { return snapPoint; }
        set { snapPoint = value; }
    }

    private void Update()
    {
        OnActionPerformed();
    }

    private void OnActionPerformed()
    {
        // NOTE: Ensure GameHelper exists in your project
        if (GameHelper.isOverUI())
        {
            return;
        }

        // 1. Handle Input (Mouse Down / Hold)
        if (Input.GetMouseButton(0))
        {
            // If we haven't started a line yet, spawn one
            if (lineManagerSpawnObject == null)
            {
                SpawnLine();
            }

            // Determine where the end of the line should be (Snap or Cursor)
            Vector3 targetPosition = (snapPoint != null) ? snapPoint.transform.position : pointTransform.position;

            // Update the line visual
            if (lineManagerSpawnObject != null)
            {
                lineManagerSpawnObject.SetOneHandLinePosition(targetPosition, targetPosition);
            }
        }
        // 2. Handle Release
        else
        {
            if (lineManagerSpawnObject != null)
            {
                lineManagerSpawnObject.OnRelease();
                lineManagerSpawnObject = null;
                
                // Optional: Auto-calculate area on every line release?
                // CalculateSurfaceArea(); 
            }
        }
    }

    private void SpawnLine()
    {
        lineManagerSpawnObject = Instantiate(lineManagerPrefab);
        lineManagerSpawnObject.SetLineColor(selectedColor);
        spawnedLines.Add(lineManagerSpawnObject);
    }

    public void ClearAllLine()
    {
        for (int i = 0; i < spawnedLines.Count; i++)
        {
            if (spawnedLines[i] != null)
            {
                Destroy(spawnedLines[i].gameObject);
            }
        }
        spawnedLines.Clear();
        UpdateSurfaceAreaText(0f);
    }

    public void UndoLines()
    {
        if (spawnedLines.Count != 0)
        {
            int lastIndex = spawnedLines.Count - 1;
            if (spawnedLines[lastIndex] != null)
            {
                Destroy(spawnedLines[lastIndex].gameObject);
            }
            spawnedLines.RemoveAt(lastIndex);
            
            // Reset text if we drop below 3 points
            if (spawnedLines.Count < 3) UpdateSurfaceAreaText(0f);
        }
    }

    // --- THE FIXED CALCULATION LOGIC ---
    public void CalculateSurfaceArea()
    {
        if (spawnedLines.Count < 3)
        {
            Debug.LogWarning("At least 3 points are required to calculate the area.");
            UpdateSurfaceAreaText(0f);
            return;
        }

        // 1. Gather Points
        List<Vector3> points = new List<Vector3>();
        foreach (var line in spawnedLines)
        {
            if (line != null)
                points.Add(line.GetStartPoint());
        }

        // 2. Calculate Area using Vector Cross Product (Triangle Fan Method)
        // This works for floors, walls, and slopes equally well.
        Vector3 totalCrossProduct = Vector3.zero;
        Vector3 rootPoint = points[0]; // Use the first point as the local anchor

        for (int i = 1; i < points.Count - 1; i++)
        {
            // Create vectors relative to the root point
            Vector3 v1 = points[i] - rootPoint;
            Vector3 v2 = points[i + 1] - rootPoint;

            // Add the cross product
            totalCrossProduct += Vector3.Cross(v1, v2);
        }

        // 3. Get Magnitude (Area in Unity Units / Meters)
        // The magnitude of the cross product is 2x the area of the triangle
        float areaInMeters = totalCrossProduct.magnitude * 0.5f;

        // 4. Convert to Centimeters (The Fix for "0.0x")
        // 1 Square Meter = 10,000 Square Centimeters
        float areaInCentimeters = areaInMeters * 10000f;

        UpdateSurfaceAreaText(areaInCentimeters);
    }

    private void UpdateSurfaceAreaText(float area)
    {
        if (surfaceAreaText != null)
        {
            // F2 formats the number to 2 decimal places (e.g., "125.50")
            surfaceAreaText.text = $"Surface Area: {area:F2} cm²";
        }
    }
}