const fs=require('fs'),read=p=>fs.readFileSync(p+'.cs','utf8').replace(/\r\n/g,'\n'),save=(p,s)=>fs.writeFileSync(p+'.cs',s);
for(const p of ['HollowCreekTarget','HollowCreekDocument']){
 let s=read(p).replace('campaign.sceneNumber==3','(campaign.sceneNumber==2 || campaign.sceneNumber==3)').replace('interaction==Interaction.Digits ||','interaction==Interaction.Acro stic || interaction==Interaction.Digits ||'.replace('Acro stic','Acrostic')).replace('(campaign.Rules.stage==Stage.Search || campaign.Rules.stage==Stage.Radio)','(campaign.Rules.stage is Stage.Search or Stage.Radio or Stage.Acro'+'stic or Stage.WeakWall)')
 save(p,s)
}
