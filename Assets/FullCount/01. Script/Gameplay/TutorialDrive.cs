using UnityEngine;
namespace FullCount
{
    internal sealed class TutorialDrive
    {
        readonly Rigidbody body;
        readonly PinballBall ball;
        readonly OutfieldResultLayout field;
        PocketTrigger target;
        bool bounced;

        public TutorialDrive(PlayerController flow)
        {
            body=flow.TrainingBall;
            ball=body.GetComponent<PinballBall>();
            field=flow.GetComponent<OutfieldResultLayout>();
        }
        public void Begin()
        {
            Stop();
            bounced = false;
            foreach(var slot in field.Slots)
                if(slot.trigger.Kind==PocketKind.HomeRun && (!target || slot.trigger.Volume.bounds.center.z>target.Volume.bounds.center.z))target=slot.trigger;
            if (!target) return;
            ball.Collided+=Reflect;
            var delta=target.Volume.bounds.center-body.position;
            const float flight=1.68f;
            body.linearVelocity = new Vector3(delta.x/flight,(1.55f-body.position.y)/flight-Physics.gravity.y*flight*.5f,delta.z/flight);
        }
        void Reflect(Collision c)
        {
            for(int i=0;i<c.contactCount;i++)
                if(!bounced && body.position.z>target.Volume.bounds.center.z && c.GetContact(i).normal.z<-.4f)
                {
                    bounced=true;
                    var offset=target.Volume.bounds.center-body.position;
                    body.linearVelocity=new Vector3(offset.x/.4f,-2f,offset.z/.4f);
                }
        }
        public void Tick()
        {
            if(!target || body.isKinematic)return;
            var delta=target.Volume.bounds.center-body.position;
            delta.y=0;
            if(bounced) return;
            // Compensate for rolling drag as the ball approaches the back wall.
            if(body.position.y>.45f && delta.z>0)
            {
                Vector3 v=body.linearVelocity;
                body.linearVelocity=new Vector3(delta.x*18/Mathf.Max(1,delta.z),v.y,18);
            }
        }
        public void Stop(){if(ball)ball.Collided-=Reflect;target=null;}
    }
}
