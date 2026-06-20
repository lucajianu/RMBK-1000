using UnityEngine;

// The blind enemy's rope/tongue. Travels forward from a fire point. If it reaches the
// player it triggers PlayerGrabHandler (the drag + mash-E sequence) and tells its owner.
// If it hits a wall/object first, it misses and disappears. A LineRenderer draws the rope
// when a usable shader is available; the mechanic works fine without it.
//
// Spawned procedurally by BlindSoundEnemy.FireTongue — no prefab/Inspector wiring needed.
namespace SurvivalHorrorDemo
{
    public class TongueProjectile : MonoBehaviour
    {
        public float speed       = 13f;
        public float maxLifetime = 2.5f;
        public float hitRadius   = 0.6f;

        BlindSoundEnemy _owner;
        GameObject      _player;
        Transform       _origin;
        Vector3         _dir;
        float           _age;
        bool            _spent;
        LineRenderer    _line;

        public void Launch(Vector3 dir, BlindSoundEnemy owner, GameObject player, Transform origin)
        {
            _dir    = dir.normalized;
            _owner  = owner;
            _player = player;
            _origin = origin;
            SetupLine();
        }

        void SetupLine()
        {
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) return; // no usable unlit shader → skip visual, mechanic still works
            _line = gameObject.AddComponent<LineRenderer>();
            _line.material        = new Material(sh);
            _line.widthMultiplier = 0.08f;
            _line.numCapVertices  = 2;
            _line.startColor      = _line.endColor = new Color(0.7f, 0.2f, 0.25f);
            _line.positionCount   = 2;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= maxLifetime) { Miss(); return; }

            // Reached the player?
            if (_player != null)
            {
                float d = Vector3.Distance(transform.position, _player.transform.position + Vector3.up);
                if (d <= hitRadius + 0.4f) { HitPlayer(); return; }
            }

            // Hit a wall before reaching the player?
            float step = speed * Time.deltaTime;
            if (Physics.Raycast(transform.position, _dir, out RaycastHit hit, step + 0.1f,
                ~0, QueryTriggerInteraction.Ignore))
            {
                bool isPlayer = hit.collider.CompareTag("Player");
                bool isOwner  = _owner != null &&
                    (hit.collider.transform == _owner.transform ||
                     hit.collider.transform.IsChildOf(_owner.transform));
                if (!isPlayer && !isOwner) { transform.position = hit.point; Miss(); return; }
            }

            transform.position += _dir * step;

            if (_line != null && _origin != null)
            {
                _line.SetPosition(0, _origin.position);
                _line.SetPosition(1, transform.position);
            }
        }

        void HitPlayer()
        {
            if (_spent) return;
            _spent = true;

            var grab = _player.GetComponent<PlayerGrabHandler>()
                    ?? _player.GetComponentInParent<PlayerGrabHandler>();
            bool grabbed = grab != null && _owner != null && grab.Grab(_owner);
            if (grabbed) _owner.OnTonguePullStart();      // grab started → owner resolves on release
            else if (_owner != null) _owner.OnTongueResolved(false); // couldn't grab → counts as a miss
            Destroy(gameObject);
        }

        void Miss()
        {
            if (_spent) return;
            _spent = true;
            if (_owner != null) _owner.OnTongueResolved(false); // tell the zombie to recover/stun
            Destroy(gameObject);
        }
    }
}
