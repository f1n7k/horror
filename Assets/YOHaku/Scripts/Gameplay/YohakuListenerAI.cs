using System.Collections.Generic;
using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class YohakuListenerAI : MonoBehaviour
    {
        private enum BrainState { Dormant, Stalking, Hunting, Attacking, Ending }

        [Header("Movement")]
        [SerializeField] private float stalkSpeed = .48f;
        [SerializeField] private float walkSpeed = 1.05f;
        [SerializeField] private float runSpeed = 4.6f;
        [SerializeField] private float crawlSpeed = .48f;
        [SerializeField] private float detectionRange = 7.5f;
        [SerializeField] private float attackRange = 1.55f;

        private CharacterController character;
        private Animator animator;
        [SerializeField] private Transform player;
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private YohakuWaypointNode[] navigationNodes = new YohakuWaypointNode[0];

        private YohakuWaypointNode[] currentRoute = new YohakuWaypointNode[0];
        private YohakuWaypointNode routeGoal;
        private int routeIndex;
        private float nextRouteRefresh;
        private BrainState state = BrainState.Dormant;
        private string currentAnimation = string.Empty;
        private Vector3 stalkPost = new Vector3(-10f, 0f, 13.5f);
        private float patrolClock;
        private float attackClock;
        private float nextNearMissTime;
        private bool caughtPlayer;

        public void Configure(Transform playerTransform, YohakuGameDirector gameDirector)
        {
            player = playerTransform;
            director = gameDirector;
        }

        public void SetNavigation(YohakuWaypointNode[] nodes)
        {
            navigationNodes = nodes ?? new YohakuWaypointNode[0];
            ResetRoute();
        }

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();

            if (character != null)
            {
                character.height = 2.35f;
                character.radius = .34f;
                character.center = new Vector3(0f, 1.175f, 0f);
                character.stepOffset = .28f;
                character.slopeLimit = 45f;
                character.minMoveDistance = 0f;
            }

            Play("Idle", .05f);
        }

        private void Update()
        {
            if (state == BrainState.Dormant || state == BrainState.Ending ||
                player == null || character == null)
                return;

            float distance = Vector3.Distance(transform.position, player.position);
            bool visible = HasLineOfSight();

            if (state == BrainState.Stalking)
            {
                if (distance <= detectionRange && visible)
                {
                    state = BrainState.Hunting;
                    ResetRoute();
                    if (director != null) director.TriggerListenerReveal();
                }
                else
                {
                    // Leave the machinery room through the west service aisle.
                    // The previous circular patrol kept the creature orbiting the diesel unit.
                    Vector3 patrolTarget = stalkPost;
                    if (FlatDistance(transform.position, stalkPost) < 1.25f)
                    {
                        patrolClock += Time.deltaTime * .35f;
                        patrolTarget += new Vector3(Mathf.Sin(patrolClock) * .85f, 0f,
                            Mathf.Cos(patrolClock) * .55f);
                    }

                    MoveAlongRoute(patrolTarget, stalkSpeed, "Stalk", .28f, stalkSpeed / .4f);
                    return;
                }
            }

            if (state == BrainState.Attacking)
            {
                attackClock -= Time.deltaTime;
                character.SimpleMove(transform.forward * .55f);

                if (attackClock <= 0f && !caughtPlayer)
                {
                    if (distance <= 2.4f && visible)
                    {
                        caughtPlayer = true;
                        if (director != null) director.PlayerLost("Слушатель добрался до вас.");
                        state = BrainState.Ending;
                    }
                    else
                    {
                        state = BrainState.Hunting;
                        Play("Run", .18f, runSpeed / 5f);
                    }
                }
                return;
            }

            if (state == BrainState.Hunting && distance < 5.2f && visible &&
                Time.time >= nextNearMissTime)
            {
                nextNearMissTime = Time.time + 48f;
                if (director != null) director.TryTriggerNearMiss();
            }

            if (distance <= attackRange && visible)
            {
                state = BrainState.Attacking;
                attackClock = .72f;
                Play("Lunge", .10f);
                return;
            }

            if (!visible && distance < 6.5f)
                MoveAlongRoute(GetRouteDestination(player.position), crawlSpeed,
                    "Crawl", .32f, crawlSpeed / .5f);
            else if (distance > 6f)
                MoveAlongRoute(GetRouteDestination(player.position), runSpeed,
                    "Run", .22f, runSpeed / 5f);
            else
                MoveAlongRoute(GetRouteDestination(player.position), walkSpeed,
                    "Walk", .28f, walkSpeed / .9f);
        }

        public void BeginStalking()
        {
            if (state != BrainState.Dormant) return;
            state = BrainState.Stalking;
            patrolClock = 0f;
            // The Listener approaches the corridor by a route that passes west of the generator.
            stalkPost = new Vector3(-10f, transform.position.y, 13.5f);
            ResetRoute();
            Play("Stalk", .3f, stalkSpeed / .4f);
        }

        public void BeginHunt()
        {
            if (state == BrainState.Ending) return;
            state = BrainState.Hunting;
            ResetRoute();
            Play("Run", .25f, runSpeed / 5f);
        }

        public void PlayStandOver(Transform playerCamera)
        {
            state = BrainState.Ending;
            if (playerCamera != null)
            {
                Quaternion facing = Quaternion.Euler(0f, playerCamera.eulerAngles.y, 0f);
                Vector3 cameraOffset = facing * new Vector3(0f, .24f, .80f);
                transform.SetPositionAndRotation(playerCamera.position - cameraOffset, facing);
            }
            Play("StandOver", .15f);
        }

        public void StopForEnding()
        {
            state = BrainState.Ending;
            Play("Idle", .2f);
        }

        private void MoveAlongRoute(Vector3 destination, float speed, string animation,
            float fade, float playbackSpeed)
        {
            Vector3 desired = destination - transform.position;
            desired.y = 0f;
            if (desired.sqrMagnitude < .12f)
            {
                character.SimpleMove(Vector3.zero);
                Play("Idle", .2f);
                return;
            }

            Vector3 direction = ChooseDirection(desired.normalized);
            if (direction.sqrMagnitude < .001f)
            {
                character.SimpleMove(Vector3.zero);
                Play("Idle", .2f);
                return;
            }

            Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing,
                1f - Mathf.Exp(-7f * Time.deltaTime));
            character.SimpleMove(direction * speed);
            Play(animation, fade, playbackSpeed);
        }

        private Vector3 ChooseDirection(Vector3 desired)
        {
            float[] angles = { 0f, 24f, -24f, 48f, -48f, 72f, -72f, 110f, -110f, 180f };
            Vector3 origin = transform.position + Vector3.up * .85f;
            Vector3 best = Vector3.zero;
            float bestScore = float.NegativeInfinity;

            foreach (float angle in angles)
            {
                Vector3 candidate = Quaternion.AngleAxis(angle, Vector3.up) * desired;
                bool blocked = Physics.SphereCast(origin, .22f, candidate, out RaycastHit hit,
                    1.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

                if (blocked && hit.collider != null)
                {
                    if (hit.collider.transform == transform ||
                        hit.collider.transform.IsChildOf(transform) ||
                        (player != null && (hit.collider.transform == player ||
                        hit.collider.transform.IsChildOf(player))))
                        blocked = false;

                    YohakuDoor door = hit.collider.GetComponentInParent<YohakuDoor>();
                    if (door != null)
                    {
                        door.OpenForCreature();
                        blocked = !door.IsOpen;
                    }
                }

                float score = Vector3.Dot(candidate, desired) - (blocked ? 1.15f : 0f);
                if (!blocked) score += .12f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = blocked ? Vector3.zero : candidate;
                }
                if (!blocked && angle == 0f) break;
            }

            return best;
        }

        private Vector3 GetRouteDestination(Vector3 destination)
        {
            if (navigationNodes == null || navigationNodes.Length == 0)
                return destination;

            YohakuWaypointNode start = ClosestNode(transform.position);
            YohakuWaypointNode goal = ClosestNode(destination);
            if (start == null || goal == null) return destination;

            if (Time.time >= nextRouteRefresh || goal != routeGoal || currentRoute.Length == 0)
            {
                currentRoute = FindRoute(start, goal);
                routeIndex = currentRoute.Length > 1 ? 1 : 0;
                routeGoal = goal;
                nextRouteRefresh = Time.time + .65f;
            }

            while (routeIndex < currentRoute.Length - 1 &&
                   FlatDistance(transform.position, currentRoute[routeIndex].transform.position) < 1.15f)
                routeIndex++;

            if (currentRoute.Length <= 1 || routeIndex >= currentRoute.Length - 1)
                return destination;

            return currentRoute[routeIndex].transform.position;
        }

        private void ResetRoute()
        {
            currentRoute = new YohakuWaypointNode[0];
            routeGoal = null;
            routeIndex = 0;
            nextRouteRefresh = 0f;
        }

        private YohakuWaypointNode ClosestNode(Vector3 position)
        {
            YohakuWaypointNode best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (YohakuWaypointNode node in navigationNodes)
            {
                if (node == null) continue;
                float distance = (node.transform.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = node;
                }
            }
            return best;
        }

        private static YohakuWaypointNode[] FindRoute(YohakuWaypointNode start,
            YohakuWaypointNode goal)
        {
            if (start == null || goal == null) return new YohakuWaypointNode[0];
            if (start == goal) return new[] { start };

            var queue = new Queue<YohakuWaypointNode>();
            var previous = new Dictionary<YohakuWaypointNode, YohakuWaypointNode>();
            queue.Enqueue(start);
            previous[start] = null;

            while (queue.Count > 0)
            {
                YohakuWaypointNode node = queue.Dequeue();
                if (node == goal) break;
                foreach (YohakuWaypointNode neighbor in node.Neighbors)
                {
                    if (neighbor == null || previous.ContainsKey(neighbor)) continue;
                    previous[neighbor] = node;
                    queue.Enqueue(neighbor);
                }
            }

            if (!previous.ContainsKey(goal)) return new YohakuWaypointNode[0];
            var route = new List<YohakuWaypointNode>();
            YohakuWaypointNode current = goal;
            while (current != null)
            {
                route.Add(current);
                current = previous[current];
            }
            route.Reverse();
            return route.ToArray();
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private bool HasLineOfSight()
        {
            if (player == null) return false;
            Vector3 origin = transform.position + Vector3.up * 1.55f;
            Vector3 target = player.position + Vector3.up * 1.15f;
            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            if (distance <= .1f) return true;

            if (Physics.Raycast(origin, delta / distance, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.transform == player || hit.transform.IsChildOf(player);

            return true;
        }

        private void Play(string animation, float fade, float playbackSpeed = 1f)
        {
            if (animator == null) return;
            animator.speed = playbackSpeed;
            if (currentAnimation == animation) return;

            int stateHash = Animator.StringToHash("Base Layer." + animation);
            animator.CrossFadeInFixedTime(stateHash, fade, 0);
            currentAnimation = animation;
        }
    }
}