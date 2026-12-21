"""Generate project-owned controllers while preserving the original imported Motion GUID/fileID pairs.
Run from any directory with Python 3; no packages needed. No importers or prefabs are edited."""
from pathlib import Path
import re
import uuid
from PrepareHumanoidFbxSidecars import sidecar_for_guid

root = Path(__file__).resolve().parents[2]
base = root / 'Assets/ThirdParty/Animation/AnimationContoller'
folder = root / 'Assets/_Project/Resources/EnemyAnimation'
controller_ns = uuid.UUID('4e9a1d2c-8f36-4f92-90b2-7b6fc325e7e4')

def write_meta(path, kind):
    meta = path.with_name(path.name + '.meta')
    guid = uuid.uuid5(controller_ns, path.name).hex
    meta.write_text(f'fileFormatVersion: 2\nguid: {guid}\n' + kind, encoding='utf-8')

def state(id, name, motion, transitions='[]'):
    if transitions != '[]':
        transitions = '\n  - {fileID: '+transitions+'}'
    else:
        transitions = ' []'
    return f"""--- !u!1102 &{id}
AnimatorState:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Speed: 1
  m_CycleOffset: 0
  m_Transitions:{transitions}
  m_StateMachineBehaviours: []
  m_Position: {{x: 50, y: 50, z: 0}}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {motion}
  m_Tag:
  m_SpeedParameter:
  m_MirrorParameter:
  m_CycleOffsetParameter:
  m_TimeParameter:
"""

def transition(id, name, mode, dst, duration, interrupt=0):
    return f"""--- !u!1101 &{id}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name:
  m_Conditions:
  - m_ConditionMode: {mode}
    m_ConditionEvent: {name}
    m_EventTreshold: 0
  m_DstStateMachine: {{fileID: 0}}
  m_DstState: {{fileID: {dst}}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: {duration}
  m_TransitionOffset: 0
  m_ExitTime: 0
  m_HasExitTime: 0
  m_HasFixedDuration: 1
  m_InterruptionSource: {interrupt}
  m_OrderedInterruption: 0
  m_CanTransitionToSelf: 0
"""

def controller(name, motion):
    y = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  serializedVersion: 5
  m_AnimatorParameters:
"""
    for param, kind in [('isAgro',4),('isPatrol',4),('isAttack',4),('Die',9),('MoveBlend',1),('CloseCombatPhase',3)]:
        y += f"""  - m_Name: {param}
    m_Type: {kind}
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
"""
    y += """  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {fileID: 110700001}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 1
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
--- !u!1107 &110700001
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Base Layer
  m_ChildStates:
  - serializedVersion: 1
    m_State: {fileID: 110200001}
    m_Position: {x: 270, y: 80, z: 0}
  - serializedVersion: 1
    m_State: {fileID: 110200002}
    m_Position: {x: 570, y: 80, z: 0}
  - serializedVersion: 1
    m_State: {fileID: 110200003}
    m_Position: {x: 570, y: 250, z: 0}
  m_ChildStateMachines: []
  m_AnyStateTransitions:
  - {fileID: 110100003}
  m_EntryTransitions: []
  m_StateMachineTransitions: {}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {x: 270, y: 250, z: 0}
  m_EntryPosition: {x: 50, y: 80, z: 0}
  m_ExitPosition: {x: 800, y: 160, z: 0}
  m_ParentStateMachinePosition: {x: 800, y: 20, z: 0}
  m_DefaultState: {fileID: 110200001}
"""
    # Always-true isAttack must not requeue its own edge while the blend is still being evaluated.
    # Any State death remains eligible to interrupt a regular atomic transition.
    y += transition(110100001,'isAttack',1,110200002,0.12)
    y += transition(110100002,'isAttack',2,110200001,0.16)
    y += transition(110100003,'Die',1,110200003,0.10)
    y += state(110200001,'Locomotion','{fileID: 20600001}','110100001')
    y += state(110200002,'Attack',motion['Attack'],'110100002')
    y += state(110200003,'Death',motion['Death'])
    y += """--- !u!206 &20600001
BlendTree:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Idle Walk Run
  m_Childs:
"""
    for idx, clip in enumerate(('Idle','Patrol','Agro')):
        y += f"""  - serializedVersion: 2
    m_Motion: {motion[clip]}
    m_Threshold: {idx}
    m_Position: {{x: 0, y: 0}}
    m_TimeScale: 1
    m_CycleOffset: 0
    m_DirectBlendParameter: MoveBlend
    m_Mirror: 0
"""
    y += """  m_BlendParameter: MoveBlend
  m_BlendParameterY: MoveBlend
  m_MinThreshold: 0
  m_MaxThreshold: 2
  m_UseAutomaticThresholds: 0
  m_NormalizedBlendValues: 0
  m_BlendType: 0
"""
    return y

folder.mkdir(exist_ok=True)
write_meta(folder, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
graphs = {}
for old, new in [('MeeleSoldierAnimatorContoller 1','Melee1'), ('MeeleSoldierAnimatorContoller 2','Melee2'),
                 ('PistolSoldierAnimatorContoller','Pistol'), ('RifleSoldierAnimatorContoller','Rifle')]:
    source = (base / (old + '.controller')).read_text(encoding='utf-8')
    motion = {}
    for chunk in source.split('--- !u!1102 &')[1:]:
        state_text = chunk.split('--- !')[0]
        state_name = re.search(r'^  m_Name: (\w+)$',state_text,re.M)[1]
        motion[state_name] = re.search(r'^  m_Motion: ({[^\n]+})$',state_text,re.M)[1]
    graphs[new] = motion
guid_re = re.compile(r'guid: ([0-9a-f]{32})')
sidecar_for_guid({guid_re.search(clip)[1] for motion in graphs.values() for clip in motion.values()})
for stem,motion in graphs.items():
    name = 'Zero' + stem
    path = folder / (name + '.controller')
    output = controller(name,motion)
    for clip in motion.values(): assert clip in output
    path.write_text('\n'.join(l.rstrip() for l in output.splitlines())+'\n',encoding='utf-8')
    write_meta(path, 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 9100000\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    print(path.relative_to(root))
print('Unity: execute ZeroHumanoidAnimationBuilder.Rebind to load actual imported clip subasset IDs.')
