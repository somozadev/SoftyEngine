# **Softy Engine 🎮🚀**

<br />
Softy Engine is a lightweight basic ECS based physics engine built using C# and SFML, designed to provide hands-on experience in real-time physics and ECS programming. 

[Softbodies](/assets/interact.gif)                  [Rigidbodies](/assets/interact2.gif)

## 🛠 Features
<br />
Rigidbodies
<br />
Softbodies
<br />
ECS architecture
<br />
Rotation for rigidbodies (real moment of inertia) and softbodies (shape matching)
<br />
Collisions between every body type: softbody-softbody, softbody-rigidbody and rigidbody-rigidbody (circles and convex polygons via SAT, with friction and torque)
<br />
Spatial hash grid broadphase
<br />
Rigid springs / joints between any two bodies, or pinned to the world (pendulums, chains, ropes)
<br />
Transform hierarchy (parent / child entities)
<br />
Dear ImGui debug panel to tweak the simulation live
<br /><br />


## 🚀 Getting Started
<br />
Prerequisites
<br />
.NET 8.0 or higher <br />
<br /><br />
### Windows / Linux

```bash
git clone https://github.com/somozadev/SoftyEngine.git
cd SoftyEngine
dotnet run --project src/SoftyEngine.Sandbox
```

### macOS (Apple Silicon or Intel)

```bash
brew install dotnet@8
export PATH="/opt/homebrew/opt/dotnet@8/bin:$PATH"
export DOTNET_ROOT="/opt/homebrew/opt/dotnet@8/libexec"

git clone https://github.com/somozadev/SoftyEngine.git
cd SoftyEngine
dotnet run --project src/SoftyEngine.Sandbox
```

SFML.Net already ships the native macOS libraries (`osx-arm64` / `osx-x64`), so nothing else needs installing.
On a Mac, right-click is a two-finger click on the trackpad, and **Cmd** works as well as **Ctrl** to change the shape.
<br /><br />

## 🗂 Project layout

```
SoftyEngine.sln
├─ src/SoftyEngine/              the engine (class library, depends only on SFML.Net)
│  ├─ Core/                      Scene, Entity, Component, SceneSystem, Transform
│  ├─ Maths/                     Vector2Utils, BoundingBox
│  ├─ Physics/                   PhysicsWorld (the system), PhysicsSettings, Integrator
│  │  ├─ Bodies/                 RigidBody, SoftBody (+ SoftBodyDefinition), PointMass, Spring
│  │  ├─ Collision/              CollisionPipeline, SpatialHashGrid, ContactSolver, ContactSide,
│  │  │  └─ Narrowphase/         SoftSoft, RigidSoft, RigidRigid and WorldBounds colliders
│  │  └─ Joints/                 DistanceJoint, JointAnchor
│  └─ Rendering/                 RenderSystem, ShapeRenderer, SoftBodyRenderer, RigidBodyShapes
├─ src/SoftyEngine.Sandbox/      the interactive demo (window, input, ImGui debug panel)
└─ tests/SoftyEngine.Tests/      xUnit tests
```

Minimal use of the engine:

```csharp
var scene = new Scene();
var physics = scene.AddSystem(new PhysicsWorld());
scene.AddSystem(new RenderSystem());

var ball = scene.CreateEntity("Ball");
ball.Add(new Transform(new Vector2f(400, 100)));
var body = ball.Add(new RigidBody(BodyShape.Circle, size: 40));
ball.Add(new ShapeRenderer(RigidBodyShapes.Outline(body, Color.White, Color.Black)));

// every frame: scene.FixedUpdate(1 / 60f) (fixed step), then scene.Render(window)
```

## 🧪 Tests

```bash
dotnet test
```

xUnit tests in `tests/` cover collisions between every body type, rotation (a tilted box tips over and rests
flat, circles roll), soft-body shape recovery, joints, the transform hierarchy and the spatial hash grid.

## 🎮 Controls
<br />
Mouse 1: Adds force to nearby actors <br />
Mouse 2: Instantiates selected body type and shape <br />
Space: Change between rigidbody and softbody for instantiation <br />
Control (or Cmd on macOS): Change between circle, square, triangle and polygon shapes for instantiation <br />
R: Resets scene <br />
J: Joint tool — press over a body (or empty space to pin to the world) for the first end, again for the second. Esc cancels <br />
P: Pause / resume, N: advance one physics step while paused <br />
H: Show / hide the debug panel <br />
<br /><br />

## 🖼 TODO List
<br />
 Bodies resting in a tight mixed pile keep a little residual velocity (positions are stable)<br />
<br />

## **📄 License**
This project is licensed under the MIT License 
