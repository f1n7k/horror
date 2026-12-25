using System.Collections.Generic;
using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class YohakuListenerAI : MonoBehaviour
    {
        private enum BrainState { Dormant, Stalking, Hunting, Attacking, Ending }

        [SerializeField] private float stalkSpeed = .55f;
        [SerializeField] private float walkSpeed = 1.45f;
        [SerializeField] private float runSpeed = 3.25f;
        [SerializeField] private float crawlSpeed = .55f;
        [SerializeField] private float detectionRange = 10f;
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
        private Vector3 patrolAnchor;
        private float patrolClock;
        private float attackClock;
        private bool caughtPlayer;

        public void Configure(Transform playerTransform, YohakuGameDirector gameDirector)
        {
            player = playerTransform;
            director = gameDirector;
            patrolAnchor = transform.position;
        }

        public void SetNavigation(YohakuWaypointNode[] nodes)
        {
            navigationNodes = nodes ?? new YohakuWaypointNode[0];
            currentRoute = new YohakuWaypointNode[0];
            routeGoal = null;
            nextRouteRefresh = 0f;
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
            }
            Play("Idle", .05f);
        }

        private void Update()
        {
            if (state == BrainState.Dormant || state == BrainState.Ending || player == null || character == null)
                return;

            float distance = Vector3.Distance(transform.position, player.position);
            bool visible = HasLineOfSight();

            if (state == BrainState.Stalking)
            {
                if (distance <= detectionRange && visible)
                    state = BrainState.Hunting;
                else
                {
                    Patrol();
                    return;
                }
            }

            if (state == BrainState.Attacking)
            {
                attackClock -= Time.deltaTime;
                character.SimpleMove(transform.forward * .75f);
                if (attackClock <= 0f && !caughtPlayer)
                {
                    if (distance <= 2.4f && visible)
                    {
                        caughtPlayer = true;
                        if (director != null) director.PlayerLost("The Listener reached you.");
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

            if (distance <= attackRange && visible)
            {
                state = BrainState.Attacking;
                attackClock = .72f;
                Play("Lunge", .10f);
                return;
            }

            Vector3 destination = state == BrainState.Hunting ? GetChaseDestination() : player.position;
            Vector3 desired = destination - transform.position;
            desired.y = 0f;
            if (desired.sqrMagnitude < .01f)
            {
                Play("Idle", .2f);
                return;
            }

            Vector3 direction = ChooseDirection(desired.normalized);
            float speed;
            if (!visible && distance < 6.5f)
            {
                speed = crawlSpeed;
                Play("Crawl", .32f, crawlSpeed / .5f);
            }
            else if (distance > 6f)
            {
                speed = runSpeed;
                Play("Run", .22f, runSpeed / 5f);
            }
            else
            {
                speed = walkSpeed;
                Play("Walk", .28f, walkSpeed / .9f);
            }

            if (direction.sqrMagnitude > .01f)
            {
                Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, facing,
                    1f - Mathf.Exp(-7f * Time.deltaTime));
                character.SimpleMove(direction * speed);
            }
        }

        public void BeginStalking()
        {
            if (state == BrainState.Dormant)
            {
                state = BrainState.Stalking;
                patrolAnchor = transform.position;
                Play("Stalk", .3f, stalkSpeed / .4f);
            }
        }

        public void BeginHunt()
        {
            if (state == BrainState.Ending) return;
            state = BrainState.Hunting;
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

        private void Patrol()
        {
            patrolClock += Time.deltaTime;
            float angle = patrolClock * .32f;
            Vector3 target = patrolAnchor + new Vector3(Mathf.Sin(angle) * 2.2f, 0f, Mathf.Cos(angle) * 2.2f);
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.magnitude > .35f)
            {
                Vector3 direction = ChooseDirection(delta.normalized);
                if (direction.sqrMagnitude > .01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(direction), 1f - Mathf.Exp(-4f * Time.deltaTime));
                    character.SimpleMove(direction * stalkSpeed);
                    Play("Stalk", .3f, stalkSpeed / .4f);
                    return;
                }
            }
            character.SimpleMove(Vector3.zero);
            Play("Idle", .35f);
        }

        private Vector3 ChooseDirection(Vector3 desired)
        {
            float[] angles = { 0f, 28f, -28f, 55f, -55f, 82f, -82f, 120f, -120f, 180f };
            Vector3 origin = transform.position + Vector3.up * .72f;
            Vector3 best = desired;
            float bestScore = float.NegativeInfinity;

            foreach (float angle in angles)
            {
                Vector3 candidate = Quaternion.AngleAxis(angle, Vector3.up) * desired;
                bool blocked = Physics.SphereCast(origin, .25f, candidate, out RaycastHit hit,
                    .95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (blocked)
                {
                    var door = hit.collider.GetComponentInParent<YohakuDoor>();
                    if (door != null) door.OpenForCreature();
                }

                float score = Vector3.Dot(candidate, desired) - (blocked ? .9f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
                if (!blocked) break;
            }
            return best;
        }

        private Vector3 GetChaseDestination()
        {
            if (navigationNodes == null || navigationNodes.Length == 0) return player.position;

            YohakuWaypointNode start = ClosestNode(transform.position);
            YohakuWaypointNode goal = ClosestNode(player.position);
            if (start == null || goal == null) return player.position;

            if (Time.time >= nextRouteRefresh || goal != routeGoal || currentRoute.Length == 0)
            {
                currentRoute = FindRoute(start, goal);
                routeIndex = currentRoute.Length > 1 ? 1 : 0;
                routeGoal = goal;
                nextRouteRefresh = Time.time + .7f;
            }

            while (routeIndex < currentRoute.Length - 1 &&
                   FlatDistance(transform.position, currentRoute[routeIndex].transform.position) < 1.05f)
                routeIndex++;

            if (currentRoute.Length <= 1 || routeIndex >= currentRoute.Length - 1)
                return player.position;

            return currentRoute[routeIndex].transform.position;
        }

        private YohakuWaypointNode ClosestNode(Vector3 position)
        {
            YohakuWaypointNode best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var node in navigationNodes)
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

        private static YohakuWaypointNode[] FindRoute(YohakuWaypointNode start, YohakuWaypointNode goal)
        {
            if (start == null || goal == null) return new YohakuWaypointNode[0];
            if (start == goal) return new[] { start };

            var queue = new Queue<YohakuWaypointNode>();
            var previous = new Dictionary<YohakuWaypointNode, YohakuWaypointNode>();
            queue.Enqueue(start);
            previous[start] = null;

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (node == goal) break;
                foreach (var neighbor in node.Neighbors)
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