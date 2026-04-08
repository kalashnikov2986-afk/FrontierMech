using System.Collections.Generic;
using UnityEngine;

public class FormationGenerator
{
    public static List<Vector3> GenerateRectangleFormation(
        List<Vector3> unitPositions,
        Vector3 destination,
        Vector3 facingDirection3d,
        int rowNum,
        float spacing)
    {
        Vector2 facingDirection = new Vector2(facingDirection3d.x, facingDirection3d.z);
        if (unitPositions.Count == 0)
            return new List<Vector3>();
        if (rowNum == 0)
            rowNum = 1;
        List<Vector3> formationPositions = new List<Vector3>();
        int cols = Mathf.CeilToInt(unitPositions.Count / (float)rowNum);
        Vector3 right = new Vector3(facingDirection.y, 0, -facingDirection.x).normalized;
        Vector3 forward = new Vector3(facingDirection.x, 0, facingDirection.y).normalized;

        // Calculate the center of the current unit positions
        Vector3 currentCenter = Vector3.zero;
        foreach (Vector3 pos in unitPositions)
        {
            currentCenter += pos;
        }
        currentCenter /= unitPositions.Count;

        // Calculate the formation positions relative to the current center
        List<Vector3> relativePositions = new List<Vector3>();
        float halfWidth = (cols - 1) * spacing / 2f;
        float halfHeight = (rowNum - 1) * spacing / 2f;

        for (int i = 0; i < rowNum; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                if (i * cols + j >= unitPositions.Count)
                    break;
                Vector3 offset = right * (j * spacing - halfWidth) + forward * (i * spacing - halfHeight);
                relativePositions.Add(currentCenter + offset);
            }
        }

        // Align the formation to the destination
        Vector3 offsetToDestination = destination - currentCenter;
        List<Vector3> possiblePositions = new List<Vector3>();
        foreach (Vector3 pos in relativePositions)
        {
            possiblePositions.Add(pos + offsetToDestination);
        }

        // Create the cost matrix for the Hungarian Algorithm
        int unitCount = unitPositions.Count;
        int[][] costMatrix = new int[unitCount][];
        for (int i = 0; i < unitCount; i++)
        {
            costMatrix[i] = new int[unitCount];
            for (int j = 0; j < unitCount; j++)
            {
                costMatrix[i][j] = (int)Vector3.Distance(unitPositions[i], possiblePositions[j]);
            }
        }

        // Solve the assignment problem using the Hungarian Algorithm
        int[] assignment = HungarianAlgorithm.FindAssignments(costMatrix);

        // Assign positions based on the optimal assignment
        foreach (int index in assignment)
        {
            formationPositions.Add(possiblePositions[index]);
        }

        return formationPositions;
    }

    public static List<Vector3> GenerateFanFormation(
     List<Vector3> unitPositions,
     Vector3 center,
     Vector3 direction3d,
     float spacing,
     float radius)
    {
        Vector2 direction = new Vector2(direction3d.x, direction3d.z);
        if (unitPositions == null || unitPositions.Count == 0)
            return new List<Vector3>();

        int count = unitPositions.Count;
        List<Vector3> possiblePositions = new List<Vector3>();
        List<Vector3> formationPositions = new List<Vector3>();

        // Normalize the direction vector to ensure consistent behavior
        if (direction == Vector2.zero)
            direction = Vector2.up; // Default direction if zero

        direction.Normalize();

        Vector3 middleDirection = new Vector3(direction.x, 0, direction.y) * radius;

        // Calculate the total arc length based on spacing and count of units
        float totalArcLength = spacing * (count - 1); // The total distance between units along the arc

        // Calculate the total angle needed to accommodate the spacing between units
        float totalAngle = totalArcLength / radius; // θ = arc length / radius

        // Calculate angle step between units
        float angleStep = count > 1 ? totalAngle / (count - 1) : 0f;

        // Offset the total angle so that the middle of the arc is centered in the given direction
        float startAngle = -totalAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            // Calculate the current angle for this unit
            float currentAngle = startAngle + (i * angleStep);

            // Create a rotation based on the current angle
            Quaternion rotation = Quaternion.Euler(0, Mathf.Rad2Deg * currentAngle, 0); // Convert radians to degrees

            // Convert the 2D direction to a 3D vector (assuming Y-up)
            Vector3 directionVector = new Vector3(direction.x, 0, direction.y);

            // Calculate the position on the arc, applying the offset to ensure centering
            Vector3 position = center + rotation * directionVector * radius - middleDirection;

            possiblePositions.Add(position);
        }

        // Create the cost matrix based on distances between current positions and possible positions
        int[][] costMatrix = new int[count][];
        for (int i = 0; i < count; i++)
        {
            costMatrix[i] = new int[count];
            for (int j = 0; j < count; j++)
            {
                costMatrix[i][j] = Mathf.RoundToInt(Vector3.Distance(unitPositions[i], possiblePositions[j]));
            }
        }

        // Solve the assignment problem using the Hungarian Algorithm
        int[] assignment = HungarianAlgorithm.FindAssignments(costMatrix);

        // Assign positions based on the optimal assignment
        foreach (int index in assignment)
        {
            if (index >= 0 && index < possiblePositions.Count)
                formationPositions.Add(possiblePositions[index]);
        }

        return formationPositions;
    }
}
