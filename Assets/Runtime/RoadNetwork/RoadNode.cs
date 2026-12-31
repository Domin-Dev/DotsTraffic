
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;


[System.Serializable]
public class RoadNode : ISelectable
{
    public struct NodeVisit
    {
        public RoadNode node;
        public ConnectionBase connection;
        public NodeVisit(RoadNode node,ConnectionBase connection = null)
        {
            this.node = node;
            this.connection = connection;
        }

        public static implicit operator NodeVisit(RoadNode node)
        {
            return new NodeVisit(node);
        }
    }
    public Vector3 Position;
    [SerializeReference] public List<ConnectionBase> links = new ();
    public int MainConnectionsCount => links.Count(x =>  x is RoadConnection);

    #region Constructors
    public RoadNode(Vector3 position)
    {
        this.Position = position;
    }   
    public RoadNode(Vector3 nodePositionA, Vector3 nodePositionB)
    {
        this.Position = nodePositionA;
        ConnectRoad(new RoadNode(nodePositionB));
    } 
    public RoadNode(RoadNode roadNode)
    {
        this.Position = roadNode.Position;
    }
    public static implicit operator RoadNode(NodeVisit nodeVisit)
    {
        return nodeVisit.node;
    }
    #endregion
    public override string ToString()
    {
        return $"Node {Position}";
    }
    #region Connect
    public void ConnectRoad(RoadNode roadNode)
    {
        var link = roadNode.links.FirstOrDefault();
  
        if(link == null || link.IsNodeB(roadNode))
            Connect(new RoadConnection(roadNode,this));
        else
            Connect(new RoadConnection(this,roadNode));
    }
    public void ConnectRoad(RoadNode roadNodeA,RoadNode roadNodeB,Vector3 handleA, Vector3 handleB, RoadConnectionSettings settings = null)
    {
        var temp = new RoadConnection(roadNodeA,roadNodeB,handleA,handleB);
        if(settings != null) temp.settings = settings;
        Connect(temp);
    } 
    public void Connect(ConnectionBase roadConnection)
    {
        if(!roadConnection.Contains(this)) return;
        var roadNode = roadConnection.GetSecond(this);
    
        if(!links.Any(x => x.Contains(roadNode)))
            links.Add(roadConnection);

        if(!roadNode.links.Any(x => x.Contains(this)))
            roadNode.links.Add(roadConnection);
    }
    #endregion
    #region GetConnections

    public bool TryGetSecondMainConnection(RoadConnection roadConnection,out RoadConnection second)
    {
        if(roadConnection.Contains(this) && TryGetRoadConnectionsAB(out var A,out var B))
        {
            if(roadConnection == A)
                second = B;
            else 
                second = A;
            return true;
        }
        second = default;
        return false;
    }
    public bool TryGetRoadConnectionsAB(out RoadConnection A,out RoadConnection B)
    {
        A = default;
        B = default;
        if(links.Count != 2) 
            return false;

        GetRoadConnectionsAB(out A,out B);
        return A != null && B != null;
    }
    public void GetRoadConnectionsAB(out RoadConnection A,out RoadConnection B)
    {
        A = default;
        B = default;

        foreach (var link in links)
        {
            if (!(link is RoadConnection connection))
                continue;

            if(link.IsNodeA(this))
                A = connection;
            else if(link.IsNodeB(this))
                B = connection;
        }
    }
    public RoadConnection GetRoadConnection()
    {
        if(links.Count > 2) return default;
        return links.FirstOrDefault(x => x is RoadConnection) as RoadConnection;
    }    
    public RoadConnection[] GetRoadConnections()
    {
        return links.Where(x => x is RoadConnection).Cast<RoadConnection>().ToArray();
    }
    public ConnectionBase GetNextConnection(params ConnectionBase[] ignore)
    {
        if(ignore == null) return links.FirstOrDefault();
        return links.FirstOrDefault(x => !ignore.Contains(x));
    }
    #endregion
    #region Visit
    public void VisitFirstLeaf(Action<RoadNode> action)
    {
        Visit((visited,stack,node) =>
        {
            if(node.node.links.Count <= 1)
            {
                action.Invoke(node);
                return true;
            }
            foreach (var link in node.node.links)
                stack.Push(link.GetSecond(node));
            return false;
        });
    }
    public void VisitNodes(Action<RoadNode> action)
    {
        Visit((visited,stack,node) =>
        {
            action.Invoke(node);
            foreach (var link in node.node.links)
                stack.Push(link.GetSecond(node));
            return false;
        });
    }
    public void VisitEdges(Action<ConnectionBase> action)
    {
        Visit((visited,stack,node) =>
        {
            foreach (var link in node.node.links)
            {
                var newNode = link.GetSecond(node);
                if(!visited.Contains(newNode))
                {
                    action.Invoke(link);
                    stack.Push(newNode);
                }
            }
            return false;
        });
    }     
    public void VisitEdges<T>(Action<T> action) where T : ConnectionBase
    {
        VisitEdges((connection) =>
        {
            T value = connection as T;
            if(value != null)
                action.Invoke(value);
        });
    }    
    public void VisitEdges(Action<ConnectionBase,ConnectionBase> action)
    {
        Visit((visited,stack,node) =>
        {
            foreach (var link in node.node.links)
            {
                var newNode = link.GetSecond(node);
                if(!visited.Contains(newNode))
                {
                    action.Invoke(node.connection,link);
                    stack.Push(new (newNode,link));
                }
            }
            return false;
        });
    }
    private void Visit(Func<HashSet<RoadNode>,Stack<NodeVisit>,NodeVisit,bool> action)
    {
        if(action == null) return;
        var visited = new HashSet<RoadNode>();
        var stack = new Stack<NodeVisit>();
        stack.Push(new NodeVisit(this));

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (!visited.Add(node.node))
                continue;       
            if(action.Invoke(visited,stack,node))
                return;
        }
    }

    #endregion
    public void SwitchConnections(RoadNode newNode = null)
    {
        foreach(var link in links)
        {
            RoadNode node = link.GetSecond(this);
            var list = node.links;
            var connection = list.FirstOrDefault(x => x.Contains(this));
            if(connection != null)
            {
                if(newNode == null || newNode == node)
                {
                    list.Remove(connection);
                }
                else
                {
                    connection.ReplaceNode(this,newNode);
                    newNode.links.Add(connection);
                }
            }
        } 
        links.Clear();
    }
    public void RemoveConnectionsWithNode(RoadNode node)
    {
        var list = links.FindAll( x => x.Contains(node));
        foreach(var element in list)
        {
            links.Remove(element);
            node.links.Remove(element);
        }
    }
    public Vector3 GetAverageVector()
    {
        if(links.Count == 0) return default;
        Vector3 averageVector = links[0].GetLocalHandle(this);
        for(int i = 1; i < links.Count; i++)
            averageVector += links[i].GetLocalHandle(this); 
        averageVector /= links.Count;
        return averageVector;
    }
    #region ISelectable
    public ISelectable GetElement(int index)
    {
        if(index >= 0 && index < links.Count)
            return links[index];
        return null;
    }
    public string[] GetElements()
    {
        return links.Select(x => x.ToString()).ToArray();
    }
    #endregion
}
