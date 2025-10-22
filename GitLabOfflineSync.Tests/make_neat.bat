rd .vs /s/q
rd obj /s/q
rd bin /s/q
rd cmakefiles /s/q
del *.user
for /d  %%i in (*) do ( 
	cd %%i
	if	exist make_neat.bat (
		@echo "make_neat"
		call make_neat 
		)
	cd ..
)
