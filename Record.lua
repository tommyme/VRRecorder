obs=obslua
local root="D:/games/BeatSaber-MultiCam/VR/"
local key,ready,started,ending,done="",false,false,false,false
local function exists(name)
 local f=io.open(root..name,"r")
 if f then f:close() return true end
 return false
end
local function mark(ext)
 local f=io.open(root..key.."."..ext,"w")
 if f then f:write("ok") f:close() end
end
function event(e)
 if e==obs.OBS_FRONTEND_EVENT_RECORDING_STARTED then mark("live") end
 if e==obs.OBS_FRONTEND_EVENT_RECORDING_STOPPED then mark("done") done=true end
end
function tick()
 if done then return end
 if exists("stop.flag") then
  if obs.obs_frontend_recording_active() then
   if not ending then ending=true obs.obs_frontend_recording_stop() end
  elseif not started then mark("idle") done=true end
  return
 end
 if not ready then
  local s=obs.obs_get_source_by_name("BS-"..key)
  if s then
   local v=obs.obs_video_info()
   if obs.obs_get_video_info(v) and obs.obs_source_get_width(s)==v.base_width and obs.obs_source_get_height(s)==v.base_height then
    mark("ready") ready=true
   end
   obs.obs_source_release(s)
  end
 elseif not started and exists("start.flag") then
  started=true obs.obs_frontend_recording_start()
 end
end
function script_load(settings)
 key=obs.obs_data_get_string(settings,"angle")
 obs.obs_frontend_add_event_callback(event)
 obs.timer_add(tick,100)
end
function script_unload()
 obs.timer_remove(tick)
 obs.obs_frontend_remove_event_callback(event)
end
