using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace SpaceRunner.Editor
{
    internal sealed class ArtMeshBuilder
    {
        static Vector2[] Rect(float w,float h,float c)=>new[]{new Vector2(-w/2+c,-h/2),new Vector2(w/2-c,-h/2),new Vector2(w/2,-h/2+c),new Vector2(w/2,h/2-c),new Vector2(w/2-c,h/2),new Vector2(-w/2+c,h/2),new Vector2(-w/2,h/2-c),new Vector2(-w/2,-h/2+c)};

        readonly List<Vector3> vertices=new(),normals=new();readonly List<Vector2> uv=new();readonly List<List<int>> triangles=new();
        public readonly List<Material> Materials=new();
        // Applied to every point/normal added from here on (orient and place sub-parts).
        public Matrix4x4 Xf=Matrix4x4.identity;
        public int TriangleCount=>triangles.Sum(t=>t.Count)/3;
        int Index(Material m){int i=Materials.IndexOf(m);if(i<0){i=Materials.Count;Materials.Add(m);triangles.Add(new List<int>());}return i;}
        public void Face(Vector3[] points,Material mat,Vector3 desired)
        {
            if(points.Length<3)return;var p=points.Select(q=>Xf.MultiplyPoint3x4(q)).ToArray();desired=Xf.MultiplyVector(desired);var n=Vector3.Cross(p[1]-p[0],p[2]-p[0]).normalized;
            if(n.sqrMagnitude<.5f)return;if(Vector3.Dot(n,desired)<0){Array.Reverse(p);n=-n;}
            int start=vertices.Count,sub=Index(mat);var u=Mathf.Abs(n.y)>.9f?Vector3.right:Vector3.Cross(Vector3.up,n).normalized;var v=Vector3.Cross(n,u);
            foreach(var point in p){vertices.Add(point);normals.Add(n);uv.Add(new Vector2(Vector3.Dot(point,u),Vector3.Dot(point,v)));}
            for(int i=1;i<p.Length-1;i++){triangles[sub].Add(start);triangles[sub].Add(start+i);triangles[sub].Add(start+i+1);}
        }
        public void Box(Vector3 center,Vector3 size,float cut,float bevel,Material mat)
        {
            cut=Mathf.Min(cut,Mathf.Min(size.x,size.y)*.45f);bevel=Mathf.Min(bevel,Mathf.Min(size.z*.4f,Mathf.Min(size.x,size.y)*.2f));
            // Eight clipped corners, with real beveled front and back edges.
            cut=Mathf.Max(cut,.00001f);
            var outer=Rect(size.x,size.y,cut);var inner=Rect(size.x-2*bevel,size.y-2*bevel,Mathf.Max(.000001f,cut-bevel*.5f));
            Vector3[] At(Vector2[] p,float z)=>p.Select(a=>center+new Vector3(a.x,a.y,z)).ToArray();
            var front=At(inner,size.z/2);var rear=At(inner,-size.z/2);var fo=At(outer,size.z/2-bevel);var ro=At(outer,-size.z/2+bevel);
            Face(front,mat,Vector3.forward);Face(rear,mat,Vector3.back);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;var normal=new Vector3(outer[j].y-outer[i].y,outer[i].x-outer[j].x,0).normalized;
                Face(new[]{fo[i],fo[j],ro[j],ro[i]},mat,normal);
                if(bevel>0){Face(new[]{front[i],front[j],fo[j],fo[i]},mat,normal+Vector3.forward);Face(new[]{ro[i],ro[j],rear[j],rear[i]},mat,normal+Vector3.back);}
            }
        }
        public void Ring(Vector2[] outer,Vector2[] inner,float back,float front,Material mat)=>Frame(outer,inner,back,front,mat,true);
        public void OpenFrame(Vector2[] outer,Vector2[] inner,float back,float front,Material mat)=>Frame(outer,inner,back,front,mat,false);
        void Frame(Vector2[] outer,Vector2[] inner,float back,float front,Material mat,bool closed)
        {
            Vector3 P(Vector2 v,float z)=>new Vector3(v.x,v.y,z);
            for(int i=0;i<(closed?outer.Length:outer.Length-1);i++)
            {
                int j=(i+1)%outer.Length;
                Face(new[]{P(outer[i],front),P(outer[j],front),P(inner[j],front),P(inner[i],front)},mat,Vector3.forward);
                Face(new[]{P(outer[i],back),P(outer[j],back),P(inner[j],back),P(inner[i],back)},mat,Vector3.back);
                var outNormal=(outer[i]+outer[j]-inner[i]-inner[j]).normalized;
                Face(new[]{P(outer[i],front),P(outer[j],front),P(outer[j],back),P(outer[i],back)},mat,new Vector3(outNormal.x,outNormal.y,0));
                Face(new[]{P(inner[i],front),P(inner[j],front),P(inner[j],back),P(inner[i],back)},mat,new Vector3(-outNormal.x,-outNormal.y,0));
            }
        }
        public void Beam(Vector3 a,Vector3 b,float width,Material mat)
        {
            var n=(b-a).normalized;var u=Vector3.Cross(n,Mathf.Abs(n.y)>.9f?Vector3.right:Vector3.up).normalized*width/2;var v=Vector3.Cross(n,u).normalized*width/2;
            var corners=new[]{u+v,-u+v,-u-v,u-v};Face(corners.Select(p=>p+a).ToArray(),mat,-n);Face(corners.Select(p=>p+b).ToArray(),mat,n);
            for(int i=0;i<4;i++){int j=(i+1)%4;Face(new[]{a+corners[i],a+corners[j],b+corners[j],b+corners[i]},mat,corners[i]+corners[j]);}
        }
        public void Barrel(float radius,float endRadius,float length,int sides,Material mat)
        {
            var zs=new[]{-length/2,-length/2+.7f,length/2-.7f,length/2};var rs=new[]{endRadius,radius,radius,endRadius};
            Vector3 P(int i,int k){float a=(i+.5f)*Mathf.PI*2/sides;return new Vector3(Mathf.Cos(a)*rs[k],Mathf.Sin(a)*rs[k],zs[k]);}
            for(int k=0;k<3;k++)for(int i=0;i<sides;i++)Face(new[]{P(i,k),P(i+1,k),P(i+1,k+1),P(i,k+1)},mat,new Vector3(P(i,k).x,P(i,k).y,0));
            Face(Enumerable.Range(0,sides).Select(i=>P(i,0)).ToArray(),mat,Vector3.back);Face(Enumerable.Range(0,sides).Select(i=>P(i,3)).ToArray(),mat,Vector3.forward);
        }
        public void Annulus(float outer,float inner,float back,float front,int sides,Material mat)
        {
            Vector2[] Points(float r)=>Enumerable.Range(0,sides).Select(i=>new Vector2(Mathf.Cos((i+.5f)*2*Mathf.PI/sides),Mathf.Sin((i+.5f)*2*Mathf.PI/sides))*r).ToArray();
            Ring(Points(outer),Points(inner),back,front,mat);
        }
        // ---- Smooth-shaded primitives (per-vertex normals) ----

        // Quad with explicit vertex normals; winding follows the averaged normal.
        public void SmoothQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud,Material mat)
        {
            var p=new[]{a,b,c,d}.Select(q=>Xf.MultiplyPoint3x4(q)).ToArray();
            var n=new[]{na,nb,nc,nd}.Select(q=>Xf.MultiplyVector(q).normalized).ToArray();var u=new[]{ua,ub,uc,ud};
            var geometric=Vector3.Cross(p[1]-p[0],p[2]-p[0])+Vector3.Cross(p[2]-p[0],p[3]-p[0]);
            if(geometric.sqrMagnitude<1e-12f)return;
            if(Vector3.Dot(geometric,n[0]+n[1]+n[2]+n[3])<0){Array.Reverse(p);Array.Reverse(n);Array.Reverse(u);}
            int start=vertices.Count,sub=Index(mat);
            for(int i=0;i<4;i++){vertices.Add(p[i]);normals.Add(n[i]);uv.Add(u[i]);}
            triangles[sub].Add(start);triangles[sub].Add(start+1);triangles[sub].Add(start+2);
            triangles[sub].Add(start);triangles[sub].Add(start+2);triangles[sub].Add(start+3);
        }

        // Surface of revolution around local +Z. profile = (z, radius) points, ordered so the solid is
        // on the right-hand side (rear -> outer -> front for a closed hull). Smooth around the axis,
        // hard creases between profile segments, so chamfers and bands read as real bevels.
        public void Lathe(Vector2[] profile,int sides,Material mat,float startDeg=0,float endDeg=360)
        {
            float span=(endDeg-startDeg)*Mathf.Deg2Rad,a0=startDeg*Mathf.Deg2Rad;
            for(int k=0;k+1<profile.Length;k++)
            {
                float z0=profile[k].x,r0=profile[k].y,z1=profile[k+1].x,r1=profile[k+1].y;
                float dz=z1-z0,dr=r1-r0;if(Mathf.Abs(dz)+Mathf.Abs(dr)<1e-5f)continue;
                for(int i=0;i<sides;i++)
                {
                    float t0=a0+span*i/sides,t1=a0+span*(i+1)/sides;
                    Vector3 P(float r,float t,float z)=>new Vector3(Mathf.Cos(t)*r,Mathf.Sin(t)*r,z);
                    Vector3 N(float t)=>new Vector3(dz*Mathf.Cos(t),dz*Mathf.Sin(t),-dr).normalized;
                    Vector2 U(float r,float t,float z)=>new Vector2(t*Mathf.Max(r,.5f),z);
                    SmoothQuad(P(r0,t0,z0),P(r0,t1,z0),P(r1,t1,z1),P(r1,t0,z1),N(t0),N(t1),N(t1),N(t0),U(r0,t0,z0),U(r0,t1,z0),U(r1,t1,z1),U(r1,t0,z1),mat);
                }
            }
            if(endDeg-startDeg<359.9f)
                foreach(var t in new[]{a0,a0+span})
                {
                    // Flat cap closing a partial revolution (convex profiles only).
                    var pts=profile.Select(q=>new Vector3(Mathf.Cos(t)*q.y,Mathf.Sin(t)*q.y,q.x)).ToArray();
                    var outward=t==a0?new Vector3(Mathf.Sin(t),-Mathf.Cos(t),0):new Vector3(-Mathf.Sin(t),Mathf.Cos(t),0);
                    Face(pts,mat,outward);
                }
        }

        // Smooth round tube between two points, capped.
        public void Tube(Vector3 a,Vector3 b,float radius,int sides,Material mat,bool caps=true)
        {
            var length=(b-a).magnitude;if(length<1e-4f)return;
            var saved=Xf;Xf=saved*Matrix4x4.TRS(a,Quaternion.LookRotation(b-a,Mathf.Abs(Vector3.Dot((b-a).normalized,Vector3.up))>.95f?Vector3.right:Vector3.up),Vector3.one);
            Lathe(caps?new[]{new Vector2(0,0),new Vector2(0,radius),new Vector2(length,radius),new Vector2(length,0)}:new[]{new Vector2(0,radius),new Vector2(length,radius)},sides,mat);
            Xf=saved;
        }

        // Raised curved panel on a cylinder of the given radius (axis +Z): outer skin plus lips.
        public void Patch(float radius,float z0,float z1,float deg0,float deg1,float height,int steps,Material mat)
        {
            float r=radius+height;
            Vector3 P(float rr,float d,float z){float t=d*Mathf.Deg2Rad;return new Vector3(Mathf.Cos(t)*rr,Mathf.Sin(t)*rr,z);}
            Vector3 N(float d){float t=d*Mathf.Deg2Rad;return new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);}
            for(int i=0;i<steps;i++)
            {
                float a=Mathf.Lerp(deg0,deg1,(float)i/steps),c=Mathf.Lerp(deg0,deg1,(float)(i+1)/steps);
                SmoothQuad(P(r,a,z0),P(r,c,z0),P(r,c,z1),P(r,a,z1),N(a),N(c),N(c),N(a),new Vector2(a*.02f*r,z0),new Vector2(c*.02f*r,z0),new Vector2(c*.02f*r,z1),new Vector2(a*.02f*r,z1),mat);
                Face(new[]{P(radius,a,z0),P(radius,c,z0),P(r,c,z0),P(r,a,z0)},mat,Vector3.back);
                Face(new[]{P(radius,a,z1),P(radius,c,z1),P(r,c,z1),P(r,a,z1)},mat,Vector3.forward);
            }
            float mid=(z0+z1)*.5f;
            Face(new[]{P(radius,deg0,z0),P(r,deg0,z0),P(r,deg0,z1),P(radius,deg0,z1)},mat,P(1,deg0-90,0));
            Face(new[]{P(radius,deg1,z0),P(r,deg1,z0),P(r,deg1,z1),P(radius,deg1,z1)},mat,P(1,deg1+90,0));
        }

        // Places the following geometry with the given position/rotation (relative to current Xf).
        public void Push(Vector3 position,Quaternion rotation){stack.Push(Xf);Xf=Xf*Matrix4x4.TRS(position,rotation,Vector3.one);}
        public void Pop(){Xf=stack.Pop();}
        readonly Stack<Matrix4x4> stack=new();

        public Mesh Make(string name)
        {
            var m=new Mesh{name=name,indexFormat=vertices.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=Materials.Count;
            for(int i=0;i<triangles.Count;i++)m.SetTriangles(triangles[i],i);m.RecalculateTangents();m.RecalculateBounds();return m;
        }
    }
}
