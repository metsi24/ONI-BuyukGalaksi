// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System;
using System.Collections.Generic;

namespace CGSM;

// The hex arithmetic of a ring that moons travel on.
internal static class OrbitMath {
    // Neither the hexes next to the center nor the ones next to another moon overlap with the hexes
    // next to a moon at this distance, so a rocket is never in orbit of two worlds at once.
    internal const int Radius = 3;

    // Other worlds have to be at least this far from the center for the same reason.
    internal const int MinWorldDistance = 2 * Radius;

    // The hex after `location` on the ring around `center`, clockwise.
    internal static bool TryNext(AxialI center, AxialI location, out AxialI next) {
        var ring = AxialUtil.GetRing(center, Radius);
        int index = ring.IndexOf(location);
        next = index < 0 ? location : ring[(index + 1) % ring.Count];
        return index >= 0;
    }

    internal static List<AxialI> Neighbors(AxialI location) => AxialUtil.GetRing(location, 1);
}

internal struct MoonStep {
    public AxialI from;
    public AxialI to;
    // whether the player has uncovered the moon on the starmap
    public bool known;

    public AxialI Delta => to - from;
}

// A rocket, or anything else that travels between hexes.
internal struct Flyer {
    public AxialI location;
    public AxialI destination;
    // on the ground, or on its way from or to it
    public bool landed;
    // false for a rocket without the fuel to fly one more hex
    public bool canMove;
    // longest path, in hexes, that can still be flown
    public int maxPath;
    // hexes to the destination before the moons moved; negative if there was no way there
    public int pathLength;
}

internal struct FlyerMove {
    public AxialI location;
    public AxialI destination;
    // the move put the flyer on a destination that it was still travelling to
    public bool arrived;
}

// Decides what becomes of everything around the moons when they move by one hex. Has no side effects
// and doesn't touch the game, so that every situation can be tested.
internal class OrbitPlanner {
    private readonly IReadOnlyList<MoonStep> moons;
    private readonly Func<AxialI, bool> isFree;
    private readonly Func<AxialI, bool> isPointOfInterest;
    private readonly Func<AxialI, AxialI, int> pathLength;

    // isFree: a hex on the map without a world on it, after the move
    // isPointOfInterest: something that a rocket may be there for
    // pathLength: hexes between two locations after the move, negative without a path
    internal OrbitPlanner(IReadOnlyList<MoonStep> moons, Func<AxialI, bool> isFree,
                          Func<AxialI, bool> isPointOfInterest,
                          Func<AxialI, AxialI, int> pathLength) {
        this.moons = moons;
        this.isFree = isFree;
        this.isPointOfInterest = isPointOfInterest;
        this.pathLength = pathLength;
    }

    // Where a destination picked before the move is now. Moons and the empty hexes in orbit of them
    // keep their meaning, everything else stays where it is.
    internal AxialI MapDestination(AxialI destination) {
        foreach (var moon in moons) {
            if (destination == moon.from) {
                return moon.to;
            }
            if (moon.known && destination.IsAdjacent(moon.from) && !isPointOfInterest(destination)) {
                var moved = destination + moon.Delta;
                if (isFree(moved)) {
                    return moved;
                }
            }
            // the moon would otherwise cover it, and it would turn into an order to land there
            if (destination == moon.to) {
                return moon.from;
            }
        }
        return destination;
    }

    internal FlyerMove Plan(Flyer flyer) {
        var move = new FlyerMove {
            location = flyer.location,
            destination = MapDestination(flyer.destination)
        };
        bool idle = flyer.location == flyer.destination;

        foreach (var moon in moons) {
            if (flyer.location == moon.from) {
                // landed, landing or taking off
                move.location = moon.to;
                return move;
            }

            bool covered = flyer.location == moon.to;
            if (InOrbit(flyer, moon, idle)) {
                move.location = OrbitLocation(flyer.location, moon);
            } else if (covered) {
                move.location = BestNeighbor(moon.to, move.destination, flyer.pathLength,
                                             moon.from);
            }
            if (move.location != flyer.location || covered) {
                break;
            }
        }

        if (move.location == flyer.location && !isFree(flyer.location) && (flyer.landed || idle)) {
            // at another world, which it doesn't leave without an order
            return move;
        }

        if (idle) {
            // has nowhere to go, whatever happened to its hex
            move.destination = move.location;
            return move;
        }

        if (move.location != move.destination && flyer.pathLength >= 0
            && flyer.pathLength <= flyer.maxPath) {
            if (TooFar(move.location, move.destination, flyer)) {
                // A moon carried the destination off or got in the way, and the rocket had just
                // enough fuel.
                move.location = BestNeighbor(move.location, move.destination, flyer.pathLength,
                                             move.location);
                AvoidDetour(flyer, ref move);
            }
        }
        move.arrived = move.location == move.destination;
        return move;
    }

    // A moon that covers the destination may be right between the rocket and the hex it came from.
    private void AvoidDetour(Flyer flyer, ref FlyerMove move) {
        foreach (var moon in moons) {
            if (flyer.destination != moon.to || !TooFar(move.location, move.destination, flyer)) {
                continue;
            }
            foreach (var hex in OrbitMath.Neighbors(moon.to)) {
                if (isFree(hex) && hex != move.location && !TooFar(move.location, hex, flyer)) {
                    move.destination = hex;
                    return;
                }
            }
        }
    }

    private bool TooFar(AxialI location, AxialI destination, Flyer flyer) {
        int length = location == destination ? 0 : pathLength(location, destination);
        return length < 0 || length > flyer.maxPath;
    }

    private bool InOrbit(Flyer flyer, MoonStep moon, bool idle) {
        if (!moon.known || !flyer.location.IsAdjacent(moon.from)) {
            return false;
        }
        if (flyer.destination == moon.from) {
            return true;
        }
        if (idle) {
            if (flyer.location == moon.to || !isPointOfInterest(flyer.location)) {
                return true;
            }
        }
        // Out of fuel. Landing takes none, so it is not lost as long as it stays next to the moon.
        return !flyer.canMove;
    }

    private AxialI OrbitLocation(AxialI location, MoonStep moon) {
        var moved = location + moon.Delta;
        if (isFree(moved)) {
            return moved;
        }
        foreach (var hex in OrbitMath.Neighbors(moon.to)) {
            if (isFree(hex)) {
                return hex;
            }
        }
        return moon.from;
    }

    // The free hex next to `location` from where the way to `destination` is as long as it was, or
    // as close to that as possible without getting longer.
    private AxialI BestNeighbor(AxialI location, AxialI destination, int wantedLength,
                                AxialI fallback) {
        var best = fallback;
        int bestScore = int.MaxValue;
        foreach (var hex in OrbitMath.Neighbors(location)) {
            if (!isFree(hex)) {
                continue;
            }
            int length = hex == destination ? 0 : pathLength(hex, destination);
            int score = length < 0 || wantedLength < 0 ? 1000
                : length <= wantedLength ? wantedLength - length
                : 100 + length - wantedLength;
            if (score < bestScore) {
                bestScore = score;
                best = hex;
            }
        }
        return best;
    }
}
