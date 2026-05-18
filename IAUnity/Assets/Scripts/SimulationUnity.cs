using CitosIALib;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class SimulationUnity : MonoBehaviour
{
    private Simulation simulation;

    private GridGraphComponent Graph
    {
        get
        {
            ConcurrentDictionary<uint, GridGraphComponent> graphs =
                simulation.Ecs.GetComponents<GridGraphComponent>();

            foreach (KeyValuePair<uint, GridGraphComponent> pair in graphs)
            {
                return pair.Value;
            }

            return null;
        }
    }


    private Dictionary<NodeType, List<Matrix4x4>> matricesByType = new Dictionary<NodeType, List<Matrix4x4>>();

    private Dictionary<EntityType, Dictionary<uint, Matrix4x4>> entityMatrices = new Dictionary<EntityType, Dictionary<uint, Matrix4x4>>();
    private Dictionary<uint, EntityType> entityTypesCache = new Dictionary<uint, EntityType>();

    public int seed;

    [Header("Agents")] public Mesh villagerMesh;
    public Material villagerMaterial;
    public Mesh BuilderMesh;
    public Material BuilderMaterial;
    public Mesh CaravanMesh;
    public Material CaravanMaterial;
    public Mesh BunnyMesh;
    public Material BunnyMaterial;
    public Mesh LionMesh;
    public Material LionMaterial;

    [Header("Resources")] public Mesh TreeMesh;
    public Material TreeMaterial;
    public Mesh DeadTreeMesh;
    public Material DeadTreeMaterial;
    public Mesh MineMesh;
    public Material MineMaterial;
    public Mesh FishMesh;
    public Material FishMaterial;

    [Header("Buildings")] public Mesh TownCenterMesh;
    public Material TownCenterMaterial;
    public Mesh TowerMesh;
    public Material TowerMaterial;

    [Header("Grid")] public Mesh gridMesh;
    public Material plainMaterial;
    public Material mountainMaterial;
    public Material sandMaterial;
    public Material lagoonMaterial;

    void Start()
    {
        simulation = new Simulation(seed);
        simulation.Init();

        BuildGridMatrices();
        InitEntityRendering();
    }

    void Update()
    {
        simulation.Update(Time.deltaTime);

        UpdateEntityMatrices();

        DrawGrid();
        DrawEntities();
    }

    private void OnDestroy()
    {
        simulation.Dispose();
    }

    private void BuildGridMatrices()
    {
        matricesByType.Clear();

        matricesByType[NodeType.Plain] = new List<Matrix4x4>();
        matricesByType[NodeType.Mountain] = new List<Matrix4x4>();
        matricesByType[NodeType.Sand] = new List<Matrix4x4>();
        matricesByType[NodeType.Lagoon] = new List<Matrix4x4>();

        GridGraphComponent graph = Graph;

        foreach (uint nodeEntity in graph.Nodes)
        {
            NodeCoordinateComponent<CoordinateType> coordinate =
                simulation.Ecs.GetComponent<NodeCoordinateComponent<CoordinateType>>(nodeEntity);

            NodeTypeComponent type =
                simulation.Ecs.GetComponent<NodeTypeComponent>(nodeEntity);

            Matrix4x4 matrix = Matrix4x4.TRS(
                new Vector3(
                    coordinate.Coordinate.X,
                    0f,
                    coordinate.Coordinate.Y),
                Quaternion.identity,
                Vector3.one * 0.10f
            );

            matricesByType[type.NodeType].Add(matrix);
        }
    }

    private void DrawGrid()
    {
        int batchSize = 1023;

        DrawByType(NodeType.Plain, plainMaterial, batchSize);
        DrawByType(NodeType.Mountain, mountainMaterial, batchSize);
        DrawByType(NodeType.Sand, sandMaterial, batchSize);
        DrawByType(NodeType.Lagoon, lagoonMaterial, batchSize);
    }

    private void DrawByType(NodeType type, Material material, int batchSize)
    {
        List<Matrix4x4> matrices = matricesByType[type];

        for (int i = 0; i < matrices.Count; i += batchSize)
        {
            int count = Mathf.Min(batchSize, matrices.Count - i);

            Graphics.DrawMeshInstanced(
                gridMesh,
                0,
                material,
                matrices.GetRange(i, count)
            );
        }
    }

    private void InitEntityRendering()
    {
        entityMatrices.Clear();

        ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions =
            simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

        ConcurrentDictionary<uint, EntityTypeComponent> types =
            simulation.Ecs.GetComponents<EntityTypeComponent>();

        foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
        {
            uint id = kvp.Key;

            if (!types.TryGetValue(id, out EntityTypeComponent typeComponent))
            {
                continue;
            }

            EntityType type = typeComponent.EntityType;

            if (!entityMatrices.ContainsKey(type))
            {
                entityMatrices.Add(type, new Dictionary<uint, Matrix4x4>());
            }

            entityTypesCache[id] = type;

            Matrix4x4 matrix = BuildMatrix(kvp.Value.Position);

            entityMatrices[type][id] = matrix;
        }
    }

    private void UpdateEntityMatrices()
    {
        ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions = simulation.Ecs.GetComponents<PositionComponent<CoordinateType>>();

        foreach (KeyValuePair<uint, PositionComponent<CoordinateType>> kvp in positions)
        {
            uint id = kvp.Key;

            EntityType type;
            if (!entityTypesCache.TryGetValue(id, out type))
            {
                continue;
            }

            Matrix4x4 newMatrix = BuildMatrix(kvp.Value.Position);

            Matrix4x4 oldMatrix;
            if (!entityMatrices[type].TryGetValue(id, out oldMatrix))
            {
                entityMatrices[type][id] = newMatrix;
                continue;
            }

            if (newMatrix != oldMatrix)
            {
                entityMatrices[type][id] = newMatrix;
            }
        }
    }

    private void DrawEntities()
    {
        int batchSize = 1023;

        DrawEntityBatch(EntityType.Villager, villagerMesh, villagerMaterial, batchSize);
        DrawEntityBatch(EntityType.Builder, BuilderMesh, BuilderMaterial, batchSize);
        DrawEntityBatch(EntityType.Caravan, CaravanMesh, CaravanMaterial, batchSize);
        DrawEntityBatch(EntityType.Rabbit, BunnyMesh, BunnyMaterial, batchSize);
        DrawEntityBatch(EntityType.Lion, LionMesh, LionMaterial, batchSize);

        DrawEntityBatch(EntityType.Tree, TreeMesh, TreeMaterial, batchSize);
        DrawEntityBatch(EntityType.DeadTree, DeadTreeMesh, DeadTreeMaterial, batchSize);
        DrawEntityBatch(EntityType.GoldMine, MineMesh, MineMaterial, batchSize);
        DrawEntityBatch(EntityType.Fish, FishMesh, FishMaterial, batchSize);

        DrawEntityBatch(EntityType.TownCenter, TownCenterMesh, TownCenterMaterial, batchSize);
        DrawEntityBatch(EntityType.Tower, TowerMesh, TowerMaterial, batchSize);
    }

    private void DrawEntityBatch(EntityType type, Mesh mesh, Material material, int batchSize)
    {
        if (!entityMatrices.TryGetValue(type, out Dictionary<uint, Matrix4x4> dict))
        {
            return;
        }

        if (dict.Count == 0)
        {
            return;
        }

        List<Matrix4x4> matrices = new List<Matrix4x4>(dict.Values);

        for (int i = 0; i < matrices.Count; i += batchSize)
        {
            int count = Mathf.Min(batchSize, matrices.Count - i);

            Graphics.DrawMeshInstanced(
                mesh,
                0,
                material,
                matrices.GetRange(i, count)
            );
        }
    }

    private Matrix4x4 BuildMatrix(CoordinateType pos)
    {
        return Matrix4x4.TRS(
            new Vector3(pos.X, 1f, pos.Y),
            Quaternion.identity,
            Vector3.one
        );
    }
}