using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_collision extension of a glTF scene: what its nodes block rigid bodies with. Each of its "physicalMaterials" has a "name", a "friction",
    /// a "restitution", a "density", a "linearDamping" and an "angularDamping"; a contact takes the product of its two frictions and the lower of its
    /// two restitutions. Its "impactType" is the impact type of the material's own objects, empty when it has none. Its "impactSounds" map an impact type,
    /// the kind of object that hits the material as the game names it, to the uris of the sound files the hit plays, relative to the scenery file,
    /// and its "impactEffects" to the names of the particle systems the hit spawns, each in its place, an empty name where none is. Its "terrainWindEffect"
    /// and "terrainHoverEffect" name the systems a body trails over it while fast and while slow, empty for none, and its "terrainParameter" has the "name",
    /// empty for none, and the three numbers of the "value" of the vector parameter it sets on them. Each of its "shapeSets" has a "name" and "shapes" a node's PE_collider places in the node's space. A shape has a "type" and a
    /// "matrix", the 16 values of a glTF transform of the shape's space into the node's, row by row: a "box" has its full "size" along its axes,
    /// a "sphere" its "radius", a "capsule" its "radius" and the "length" between the centres of its half spheres along its Y axis, a "convex" shape
    /// the hull of its "points", an accessor of VEC3, and "triangles" their "positions" and "indices", accessors, solid on the side glTF draws as their front.
    /// </summary>
    public sealed class SceneryCollisionExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_collision";

        public SceneryCollisionExtension(Scene ParentScene)
        {
        }
    }
}
